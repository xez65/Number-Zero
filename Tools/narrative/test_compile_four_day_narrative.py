import importlib.util
import json
import re
import unittest
from collections import Counter
from pathlib import Path


SPEC = importlib.util.spec_from_file_location('narrative_compiler', Path(__file__).with_name('compile-four-day-narrative.py'))
COMPILER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(COMPILER)


class ScreenplayCompilationTests(unittest.TestCase):
    def test_every_approved_character_line_survives_once_in_the_compiled_story(self):
        text = COMPILER.SOURCE.read_text(encoding='utf-8').split('## 附录一', 1)[0]
        expected = Counter(re.findall(r'^\*\*(.*?)\*\*\s*(.*)$', text, re.M))
        revised_ids = set(json.loads(COMPILER.FINALE_REVISION.read_text(encoding='utf-8'))['nodes'])
        supplementary_sequences = {'epilogue.' + x for x in ['fire','partner','sheltered','fox','ashes']}
        # The 2026-10-28 supplement supersedes these original ending lines, preserving their IDs.
        # Count only the 1,033 unchanged nodes against the approved screenplay.
        # Build the original ending lines from the unchanged source through the compiler without overrides.
        apply = COMPILER.apply_finale_revision
        try:
            COMPILER.apply_finale_revision = lambda seqs: None
            old = COMPILER.compile_content(include_relationship_revision=False)
        finally:
            COMPILER.apply_finale_revision = apply
        for seq in old['sequences']:
            for node in seq['nodes']:
                if node['id'] in revised_ids and node['speaker'] != '旁白':
                    expected[(node['speaker'], node['text'])] -= 1
        expected += Counter()
        actual = Counter((n['speaker'], n['text']) for s in COMPILER.compile_content(include_relationship_revision=False)['sequences'] if s['id'] not in supplementary_sequences
                         for n in s['nodes'] if n['kind'] == 'line' and n['speaker'] != '旁白' and n['id'] not in revised_ids and '.v3-' not in n['id'])
        self.assertEqual(expected, actual)

    def test_checked_in_content_is_reproducible_from_approved_source(self):
        expected = json.dumps(COMPILER.compile_content(), ensure_ascii=False, indent=2) + '\n'
        self.assertEqual(COMPILER.OUTPUT.read_text(encoding='utf-8'), expected)

    def test_finale_revision_preserves_saved_node_ids_conditions_and_behavior(self):
        current = COMPILER.compile_content(include_relationship_revision=False)
        apply = COMPILER.apply_finale_revision
        try:
            COMPILER.apply_finale_revision = lambda seqs: None
            original = COMPILER.compile_content(include_relationship_revision=False)
        finally:
            COMPILER.apply_finale_revision = apply
        revised = json.loads(COMPILER.FINALE_REVISION.read_text(encoding='utf-8'))['nodes']
        before = [n for s in original['sequences'] for n in s['nodes']]
        after = [n for s in current['sequences'] for n in s['nodes']]
        self.assertEqual([n['id'] for n in before], [n['id'] for n in after])
        for old, new in zip(before, after):
            if old['id'] not in revised:
                self.assertEqual(old, new)
            else:
                self.assertEqual({k: v for k, v in old.items() if k not in ('text', 'title')},
                                 {k: v for k, v in new.items() if k not in ('text', 'title')})
                self.assertEqual(new['text'], revised[new['id']]['text'])


if __name__ == '__main__':
    unittest.main()
