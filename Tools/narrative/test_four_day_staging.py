import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location('staged_narrative', Path(__file__).with_name('compile-four-day-narrative.py'))
COMPILER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(COMPILER)


class SceneStagingTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = COMPILER.compile_content()
        cls.nodes = {n['id']: n for s in cls.data['sequences'] for n in s['nodes']}

    def test_low_grade_memory_does_not_name_the_unseen_person_in_subtitles_or_models(self):
        node = self.nodes['day1.post-tea.c9a6d40e2dcd.1']
        self.assertEqual(node['context'], '过去 · 茶馆灶间')
        self.assertEqual(node['guestId'], '')
        self.assertFalse(any(word in n['context'] for n in self.nodes.values()
                             for word in ['已经相爱', '所有等级', '互相替代', '玩家', '有限片段', '不能指认']))

    def test_grade_branches_keep_their_own_people_and_location(self):
        self.assertEqual(self.nodes['day2.post-tea.7e94f23b71ab.1']['guestId'], 'anon')
        self.assertEqual(self.nodes['day2.post-tea.0d0de93819cc.1']['guestId'], '')
        self.assertEqual(self.nodes['day4.post-tea.79a3aca48983.1']['context'], '过去 · 丹凤门外层')

    def test_return_to_present_restores_tomori_and_keeps_its_saved_node_id(self):
        for identity in ['day3.conversation.ff18836269a0.1', 'day3.conversation.1b2c186bffb6.1',
                         'day3.conversation.32e8ed0e365d.1']:
            self.assertTrue(self.nodes[identity]['context'].startswith('当下'))
            self.assertEqual(self.nodes[identity]['guestId'], 'tomori')

    def test_narration_keeps_the_customer_while_tea_is_prepared_and_served(self):
        self.assertEqual(self.nodes['day1.pre-brew.76d5eea721a4.1']['guestId'], 'suyo')
        self.assertEqual(self.nodes['day1.post-tea.e54aca1bcd19.1']['guestId'], 'suyo')

    def test_explicitly_present_people_remain_visible_in_action_narration(self):
        arrival = [n for n in self.nodes.values() if '素世站在两张椅子之间' in n.get('text', '')]
        self.assertTrue(arrival)
        self.assertTrue(all(n['guestId'] == 'suyo' for n in arrival))
        separation = [n for n in self.nodes.values() if n['context'] == '过去 · 被捕后的分离处']
        self.assertTrue(separation)
        self.assertTrue(all(n['guestId'] == 'anon' and n['grades'] == 'A' for n in separation))

    def test_reordering_grade_branches_does_not_change_their_initial_staging(self):
        source = COMPILER.SOURCE.read_text(encoding='utf-8')
        heading = source.index('### 第五场 窄檐下不用报时')
        a = source.index('【A 级回忆，完整版本。】', heading)
        b = source.index('【B 级回忆，局部版本。】', a)
        c = source.index('【C 级回忆，身体片段。】', b)
        reordered = source[:a] + source[b:c] + source[a:b] + source[c:]
        original = Path.read_text

        def read(path, *args, **kwargs):
            return reordered if path == COMPILER.SOURCE else original(path, *args, **kwargs)

        with patch.object(Path, 'read_text', read):
            changed = {n['id']: n for s in COMPILER.compile_content()['sequences'] for n in s['nodes']}
        for identity in ['day2.post-tea.7e94f23b71ab.1', 'day2.post-tea.0d0de93819cc.1']:
            self.assertEqual(changed[identity]['context'], self.nodes[identity]['context'])
            self.assertEqual(changed[identity]['guestId'], self.nodes[identity]['guestId'])


if __name__ == '__main__':
    unittest.main()
