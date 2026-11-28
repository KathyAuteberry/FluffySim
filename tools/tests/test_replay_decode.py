import contextlib
import io
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from replay_decode import Decoder, main, packed_position
from replay_inspector import DATA_START, ReplayError, SEGMENT

BUILD = 14251429
PLAYER, OTHER_PLAYER, BOSS, HELPER = 0x10ABCDEF, 0x10FEDCBA, 0x40001234, 0x40001235


def packed(value):
    return round((value + 1000) / 2000 * 65535)


def replay_bytes(records, build=BUILD, chapters=()):
    payload = b''.join(SEGMENT.pack(op, len(data), ms, actor) + data for op, ms, actor, data in records)
    header = bytearray(DATA_START)
    header[:12] = b'FFXIVREPLAY\0'
    struct.pack_into('<hhIIII', header, 12, 5, 3, build, 0, 100000, 100000)
    struct.pack_into('<i', header, 0x48, len(payload))
    struct.pack_into('<i', header, 0x68, len(chapters))
    for i, (kind, ms) in enumerate(chapters):
        offset = sum(SEGMENT.size + len(r[3]) for r in records if r[1] < ms)
        struct.pack_into('<iII', header, 0x6C + 12 * i, kind, offset, ms)
    return bytes(header) + payload


def cast(action=25546, seconds=2.7, target=BOSS, x=100.0, z=90.0):
    p = bytearray(32)
    struct.pack_into('<HBBIfIH', p, 0, action & 0xFFFF, 1, 35, action, seconds, target, 0xFFFF)
    struct.pack_into('<HHH', p, 24, packed(x), packed(0.0), packed(z))
    return bytes(p)


def actor_control(category, *params):
    p = bytearray(24)
    struct.pack_into('<HH4I', p, 0, category, 0, *(list(params) + [0] * (4 - len(params))))
    return bytes(p)


def spawn(base=12604, name=3632):
    p = bytearray(656)
    struct.pack_into('<II', p, 64, base, name)
    struct.pack_into('<H', p, 114, 0x3FFF)
    struct.pack_into('<fff', p, 512, -15.0, 0.0, 5.0)
    return bytes(p)


def action_effect1(action, target):
    p = bytearray(120)
    struct.pack_into('<IIII', p, 0, target, 0, action, 7)
    p[33] = 1
    p[42] = 3
    struct.pack_into('<H', p, 48, 12345)
    struct.pack_into('<I', p, 112, target)
    return bytes(p)


def action_effect8(action, targets):
    p = bytearray(632)
    struct.pack_into('<IIII', p, 0, targets[0], 0, action, 8)
    p[33] = len(targets)
    for i, target in enumerate(targets):
        p[42 + 64 * i] = 3
        struct.pack_into('<I', p, 560 + 8 * i, target)
    return bytes(p)


def effect_result(target, status, seconds, source):
    p = bytearray(96)
    p[0] = 1
    struct.pack_into('<I', p, 8, target)
    p[25] = 1
    struct.pack_into('<BBHHHfI', p, 28, 1, 0, status, 0, 0, seconds, source)
    return bytes(p)


def status_list(*entries):
    p = bytearray(384)
    for i, (status, seconds, source) in enumerate(entries):
        struct.pack_into('<HHfI', p, 20 + 12 * i, status, 0, seconds, source)
    return bytes(p)


def move(x, z):
    p = bytearray(16)
    p[1] = 128
    struct.pack_into('<HHH', p, 6, packed(x), packed(0.0), packed(z))
    return bytes(p)


RECORDS = [
    (0x0176, 500, BOSS, spawn()),
    (0x0160, 1500, BOSS, cast()),
    (0x02DF, 2000, PLAYER, actor_control(34, 319)),
    (0x02DF, 2100, BOSS, actor_control(35, 0, 84, OTHER_PLAYER, 15)),
    (0x02DF, 2200, PLAYER, actor_control(21, 2756)),
    (0x02DF, 2300, BOSS, actor_control(13, 1, 2)),
    (0x0097, 2400, 0, struct.pack('<IIB', 0x8003759A, 0x00020001, 3) + bytes(3)),
    (0x0190, 2500, BOSS, action_effect1(25546, PLAYER)),
    (0x0233, 2600, HELPER, action_effect8(26378, [PLAYER, OTHER_PLAYER])),
    (0x0293, 2700, PLAYER, effect_result(PLAYER, 2902, 11.96, BOSS)),
    (0x015D, 2800, PLAYER, status_list((3743, 24.0, BOSS), (3788, 24.0, BOSS))),
    (0x00AE, 2900, OTHER_PLAYER, move(105.5, 94.25)),
    (0x03A6, 3000, BOSS, struct.pack('<HHIfffI', 0, 0, 0, 100.0, 0.0, 85.0, 0)),
    (0x0999, 3100, BOSS, b'unknown'),
]


class ReplayDecodeTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.path = Path(self.folder.name) / 'fixture.dat'
        self.path.write_bytes(replay_bytes(RECORDS, chapters=((1, 1000),)))

    def tearDown(self):
        self.folder.cleanup()

    def events(self, **kwargs):
        with Decoder(self.path, **kwargs) as decoder:
            return list(decoder.events())

    def by_kind(self, events):
        return {e['kind']: e for e in events}

    def test_every_kind_decodes(self):
        events = self.by_kind(self.events())
        self.assertEqual(events['npc_spawn']['bnpc_base'], 12604)
        self.assertEqual(events['npc_spawn']['bnpc_name'], 3632)
        self.assertEqual((events['npc_spawn']['x'], events['npc_spawn']['z']), (-15.0, 5.0))
        self.assertAlmostEqual(events['npc_spawn']['rotation'], -1.5708, delta=0.001)
        c = events['cast']
        self.assertEqual((c['action'], c['cast_s'], c['omen_byte']), (25546, 2.7, 35))
        self.assertAlmostEqual(c['x'], 100.0, delta=0.02)
        self.assertAlmostEqual(c['z'], 90.0, delta=0.02)
        self.assertAlmostEqual(c['rotation'], 3.1416, delta=0.001)
        self.assertEqual(events['head_marker']['icon'], 319)
        self.assertEqual(events['tether']['tether'], 84)
        self.assertEqual(events['status_loss']['status'], 2756)
        self.assertEqual(events['actor_control']['category'], 13)
        self.assertEqual(events['map_effect'], dict(events['map_effect'], director='0x8003759A',
                                                    state='0x00020001', index=3))
        self.assertEqual(events['status_gain']['status'], 2902)
        self.assertEqual(events['status_gain']['duration_s'], 11.96)
        self.assertEqual([s['status'] for s in events['status_list']['statuses']], [3743, 3788])
        self.assertAlmostEqual(events['move']['x'], 105.5, delta=0.02)
        self.assertEqual((events['set_pos']['x'], events['set_pos']['z']), (100.0, 85.0))
        self.assertNotIn('unknown', [e['kind'] for e in self.events()])

    def test_action_effect_targets_for_one_and_eight_slots(self):
        effects = [e for e in self.events() if e['kind'] == 'action_effect']
        single, multi = effects
        self.assertEqual(single['action'], 25546)
        self.assertEqual(single['targets'], [dict(target='p01', effects=[dict(type=3, value=12345)])])
        self.assertEqual([t['target'] for t in multi['targets']], ['p01', 'p02'])

    def test_actor_ids_are_aliased_per_kind(self):
        events = self.by_kind(self.events())
        self.assertEqual(events['npc_spawn']['actor'], 'n0001')
        self.assertEqual(events['head_marker']['target'], 'p01')
        self.assertEqual(events['tether']['target'], 'p02')
        sources = [e['source'] for e in self.events() if e['kind'] == 'action_effect']
        self.assertEqual(sources, ['n0001', 'n0002'])
        text = json.dumps(self.events())
        self.assertNotIn(str(PLAYER), text)
        self.assertNotIn('10ABCDEF', text.upper())

    def test_raw_ids_keep_real_actors(self):
        events = self.by_kind(self.events(raw_ids=True))
        self.assertEqual(events['head_marker']['target'], '0x10ABCDEF')

    def test_times_are_relative_to_the_pull_start(self):
        events = self.by_kind(self.events())
        self.assertIsNone(events['npc_spawn']['pull'])
        self.assertEqual((events['cast']['pull'], events['cast']['t']), (0, 0.5))

    def test_unknown_build_is_rejected(self):
        self.path.write_bytes(replay_bytes(RECORDS, build=1))
        with self.assertRaises(ReplayError):
            Decoder(self.path)

    def test_cli_filters_and_labels(self):
        sheets = Path(self.folder.name)
        (sheets / 'Action.csv').write_text('#,Name\n25546,Ascalon\'s Mercy Revealed\n', encoding='utf-8')
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            self.assertEqual(main([str(self.path), '--kind', 'cast', '--names', str(sheets)]), 0)
        rows = [json.loads(line) for line in out.getvalue().splitlines()]
        self.assertEqual([r['action_label'] for r in rows], ["Ascalon's Mercy Revealed"])
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            main([str(self.path), '--kind', 'head_marker', '--npc-only'])
        self.assertEqual(out.getvalue(), '')

    def test_cli_pull_table(self):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            main([str(self.path), '--pulls'])
        self.assertEqual(json.loads(out.getvalue()), dict(pull=0, start_s=1.0, length_s=99.0))

    def test_packed_position_round_trip(self):
        self.assertAlmostEqual(packed_position(packed(-12.5)), -12.5, delta=0.02)


if __name__ == '__main__':
    unittest.main()
