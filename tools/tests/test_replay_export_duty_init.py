from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from replay_export_duty_init import pick_barrier

START = (2000182, 0x9B0F6F, 0x9B0F57, (0.0, -10.0, 130.7), 0.0)
LOOSE = (2007457, 0x9A1BE9, 0, (0.0, 0.0, 23.5), 0.0)
ROOM = (2000182, 0x9A1BE6, 0x9A1BDD, (0.0, 0.0, 23.8), 0.0)
OTHER_ROOM = (2000182, 0x9A1A16, 0x9A1A1F, (200.3, -300.0, 25.8), 0.0)


class PickBarrierTests(unittest.TestCase):
    def test_first_opened_without_a_room(self):
        self.assertEqual(pick_barrier([START, ROOM]), START)

    def test_nearest_room_barrier_with_both_layouts(self):
        self.assertEqual(pick_barrier([START, LOOSE, ROOM, OTHER_ROOM], (0.0, 0.0)), ROOM)
        self.assertEqual(pick_barrier([START, LOOSE, ROOM, OTHER_ROOM], (200.0, 0.0)), OTHER_ROOM)

    def test_none_when_nothing_qualifies(self):
        self.assertIsNone(pick_barrier([], None))
        self.assertIsNone(pick_barrier([LOOSE], (0.0, 0.0)))


if __name__ == '__main__':
    unittest.main()
