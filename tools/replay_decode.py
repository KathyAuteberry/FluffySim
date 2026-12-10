#!/usr/bin/env python3
"""Decode native Duty Recorder packets into an event timeline.

Opcodes and payload layouts change with each game build; OPCODES lists the builds whose layouts
were checked against an IINACT log and a RaidTrace capture of the same session. Actor IDs are
replaced by per-file aliases (p01… for players, n0001… for everything else) unless --raw-ids is
given. Player names are never decoded. Output is JSON lines, one event per line, with `pull`
(index of the chapter-table pull start, or null before the first) and `t` (seconds from it).
"""
import argparse
import csv
import json
import math
import os
from pathlib import Path
import struct
import sys

from replay_inspector import Replay, ReplayError

OPCODES = {
    14251429: dict(cast=0x0160, actor_control=0x02DF, map_effect=0x0097, npc_spawn=0x0176,
                   move=0x00AE, set_pos=0x03A6, action_effect1=0x0190, action_effect8=0x0233,
                   action_effect16=0x0119, effect_result=0x0293, status_list=0x015D),
    # Map effects not identified for this build.
    14363655: dict(cast=0x0324, actor_control=0x0175, npc_spawn=0x012C,
                   move=0x03C2, set_pos=0x03AB, action_effect1=0x034A, action_effect8=0x0368,
                   action_effect16=0x02BC, effect_result=0x025D, status_list=0x0393, npc_yell=0x00B9),
}
# Byte offset of the u64 target list in each ActionEffect variant. Effect slots, 8 per target of
# 8 bytes each (u8 type, five u8 params, u16 value), start at EFFECTS.
ACTION_EFFECT_TARGETS = {1: 112, 8: 560, 16: 1080}
EFFECTS = 42
CHAPTER_PULL_START, CHAPTER_PULL_END = 1, 2
HEAD_MARKER, TETHER, STATUS_LOSS = 34, 35, 21
KINDS = ('cast', 'head_marker', 'tether', 'status_loss', 'actor_control', 'map_effect', 'npc_spawn',
         'move', 'set_pos', 'action_effect', 'status_gain', 'status_list', 'npc_yell')


def packed_position(value):
    return value / 65535 * 2000 - 1000


def packed_rotation(value):
    return value / 65535 * 2 * math.pi - math.pi


def is_player(actor):
    return actor >> 28 == 1


class Decoder:
    def __init__(self, path, raw_ids=False, opcodes=None):
        self.replay = Replay(path)
        build = self.replay.header['game_build']
        table = opcodes or OPCODES.get(build)
        if table is None:
            self.replay.close()
            raise ReplayError(f'no opcode table for game build {build}')
        self.handlers = {table[name]: getattr(self, '_' + name.rstrip('0123456789'))
                         for name in table}
        self.raw_ids = raw_ids
        self.aliases = {}
        self.pull_starts = [c['ms'] for c in self.replay.chapters if c['type'] == CHAPTER_PULL_START]

    def close(self):
        self.replay.close()

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.close()

    def actor(self, value):
        if value in (0, 0xE0000000):
            return None
        if self.raw_ids:
            return f'0x{value:08X}'
        if value not in self.aliases:
            players = sum(1 for k in self.aliases if is_player(k))
            self.aliases[value] = (f'p{players + 1:02d}' if is_player(value)
                                   else f'n{len(self.aliases) - players + 1:04d}')
        return self.aliases[value]

    def pull(self, ms):
        index = None
        for i, start in enumerate(self.pull_starts):
            if ms >= start:
                index = i
        return index

    def events(self):
        for segment in self.replay.segments():
            handler = self.handlers.get(segment.opcode)
            if handler is None:
                continue
            payload = bytes(self.replay.payload(segment))
            for kind, fields in handler(segment.actor, payload):
                pull = self.pull(segment.ms)
                t = (segment.ms - (self.pull_starts[pull] if pull is not None else 0)) / 1000
                yield dict(kind=kind, ms=segment.ms, pull=pull, t=round(t, 3), **fields)

    def _cast(self, actor, p):
        action, = struct.unpack_from('<I', p, 4)
        seconds, target, rotation = struct.unpack_from('<fIH', p, 8)
        x, y, z = (packed_position(v) for v in struct.unpack_from('<HHH', p, 24))
        yield 'cast', dict(source=self.actor(actor), action=action, cast_s=round(seconds, 3),
                           target=self.actor(target), rotation=round(packed_rotation(rotation), 3),
                           x=round(x, 2), y=round(y, 2), z=round(z, 2), omen_byte=p[3])

    def _actor_control(self, actor, p):
        category, = struct.unpack_from('<H', p)
        params = list(struct.unpack_from('<IIII', p, 4))
        if category == HEAD_MARKER:
            yield 'head_marker', dict(target=self.actor(actor), icon=params[0])
        elif category == TETHER:
            yield 'tether', dict(source=self.actor(actor), tether=params[1], target=self.actor(params[2]))
        elif category == STATUS_LOSS:
            yield 'status_loss', dict(target=self.actor(actor), status=params[0])
        else:
            yield 'actor_control', dict(actor=self.actor(actor), category=category, params=params)

    def _map_effect(self, actor, p):
        director, state, index = struct.unpack_from('<IIB', p)
        yield 'map_effect', dict(director=f'0x{director:08X}', state=f'0x{state:08X}', index=index)

    def _npc_spawn(self, actor, p):
        base, name = struct.unpack_from('<II', p, 64)
        rotation, = struct.unpack_from('<H', p, 114)
        x, y, z = struct.unpack_from('<fff', p, 512)
        yield 'npc_spawn', dict(actor=self.actor(actor), bnpc_base=base, bnpc_name=name,
                                x=round(x, 2), y=round(y, 2), z=round(z, 2), rotation=round(packed_rotation(rotation), 3))

    def _move(self, actor, p):
        x, y, z = (packed_position(v) for v in struct.unpack_from('<HHH', p, 6))
        yield 'move', dict(actor=self.actor(actor), rotation=round(p[1] / 255 * 2 * math.pi - math.pi, 3),
                           x=round(x, 2), y=round(y, 2), z=round(z, 2))

    def _set_pos(self, actor, p):
        rotation, = struct.unpack_from('<H', p)
        x, y, z = struct.unpack_from('<fff', p, 8)
        yield 'set_pos', dict(actor=self.actor(actor), rotation=round(packed_rotation(rotation), 3),
                              x=round(x, 2), y=round(y, 2), z=round(z, 2))

    def _action_effect(self, actor, p):
        slots = next((n for n, offset in ACTION_EFFECT_TARGETS.items() if offset + 8 * n <= len(p)
                      and len(p) - offset - 8 * n <= 8), None)
        main, _, action, sequence = struct.unpack_from('<IIII', p)
        count = min(p[33], slots or 0)
        targets = []
        for i in range(count):
            target, = struct.unpack_from('<I', p, ACTION_EFFECT_TARGETS[slots] + 8 * i)
            effects = [dict(type=p[o], value=struct.unpack_from('<H', p, o + 6)[0])
                       for o in range(EFFECTS + 64 * i, EFFECTS + 64 * (i + 1), 8) if p[o]]
            targets.append(dict(target=self.actor(target), effects=effects))
        yield 'action_effect', dict(source=self.actor(actor), action=action, sequence=sequence,
                                    animation_target=self.actor(main), targets=targets)

    def _effect_result(self, actor, p):
        target, = struct.unpack_from('<I', p, 8)
        for i in range(min(p[25], 4)):
            offset = 28 + 16 * i
            status, param = struct.unpack_from('<HH', p, offset + 2)
            seconds, source = struct.unpack_from('<fI', p, offset + 8)
            if status:
                yield 'status_gain', dict(target=self.actor(target), status=status, param=param,
                                          duration_s=round(seconds, 2), source=self.actor(source))

    def _npc_yell(self, actor, p):
        speaker, = struct.unpack_from('<I', p)
        name, yell = struct.unpack_from('<IH', p, 8)
        yield 'npc_yell', dict(source=self.actor(speaker), bnpc_name=name, yell=yell)

    def _status_list(self, actor, p):
        statuses = []
        for offset in range(20, 380, 12):
            status, param = struct.unpack_from('<HH', p, offset)
            seconds, source = struct.unpack_from('<fI', p, offset + 4)
            if status:
                statuses.append(dict(status=status, param=param, duration_s=round(seconds, 1),
                                     source=self.actor(source)))
        yield 'status_list', dict(actor=self.actor(actor), statuses=statuses)


def load_names(folder):
    def sheet(name):
        path = Path(folder) / name
        if not path.exists():
            return {}
        with path.open(encoding='utf-8') as handle:
            rows = csv.reader(handle)
            next(rows)
            return {int(r[0]): r[1] for r in rows if r and r[0].isdigit()}
    return dict(action=sheet('Action.csv'), status=sheet('Status.csv'), bnpc_name=sheet('BNpcName.csv'))


def annotate(event, names):
    for key in ('action', 'status', 'bnpc_name'):
        if key in event and names[key].get(event[key]):
            event[key + '_label'] = names[key][event[key]]
    for item in event.get('statuses', ()):
        if names['status'].get(item['status']):
            item['status_label'] = names['status'][item['status']]
    return event


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('replay', type=Path)
    parser.add_argument('--kind', action='append', choices=KINDS, help='only these kinds (repeatable)')
    parser.add_argument('--pull', type=int, action='append', help='only these pull indices (repeatable)')
    parser.add_argument('--npc-only', action='store_true', help='drop events whose main actor is a player')
    parser.add_argument('--names', type=Path, help='folder with Action/Status/BNpcName CSVs (xivapi datamining)')
    parser.add_argument('--raw-ids', action='store_true', help='keep real actor IDs (identifying; never commit)')
    parser.add_argument('--pulls', action='store_true', help='print the pull table instead of events')
    args = parser.parse_args(argv)
    names = load_names(args.names) if args.names else None
    try:
        with Decoder(args.replay, raw_ids=args.raw_ids) as decoder:
            if args.pulls:
                bounds = [c['ms'] for c in decoder.replay.chapters if c['type'] in (CHAPTER_PULL_START, CHAPTER_PULL_END)]
                for i, start in enumerate(decoder.pull_starts):
                    following = [ms for ms in bounds if ms > start]
                    end = following[0] if following else decoder.replay.header['total_ms']
                    print(json.dumps(dict(pull=i, start_s=start / 1000, length_s=(end - start) / 1000)))
                return 0
            for event in decoder.events():
                if args.kind and event['kind'] not in args.kind:
                    continue
                if args.pull and event['pull'] not in args.pull:
                    continue
                main_actor = event.get('source') or event.get('actor') or event.get('target')
                if args.npc_only and main_actor and main_actor.startswith(('p', '0x1')):
                    continue
                print(json.dumps(annotate(event, names) if names else event, ensure_ascii=False))
        return 0
    except BrokenPipeError:
        # Reader closed early (e.g. `| head`); silence the interpreter's own flush at exit.
        os.dup2(os.open(os.devnull, os.O_WRONLY), sys.stdout.fileno())
        return 0
    except (ReplayError, OSError) as e:
        print(f'decode failed: {e if isinstance(e, ReplayError) else type(e).__name__}', file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
