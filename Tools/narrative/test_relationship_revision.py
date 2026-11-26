"""Text revision must not invalidate saved cursors or cinematic bindings."""
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

SPEC = importlib.util.spec_from_file_location('relationship_compiler', Path(__file__).with_name('compile-four-day-narrative.py'))
COMPILER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(COMPILER)


class RelationshipRevisionTests(unittest.TestCase):
    def apply_fixture(self, changes, sequences=None):
        sequences = sequences or [{'id': 'scene', 'nodes': [
            {'id': 'scene.1', 'kind': 'line', 'text': '茶：{{base}}', 'speakerId': 'taki'},
            {'id': 'scene.choice', 'kind': 'choice', 'text': '选择', 'options': []}]}]
        with tempfile.TemporaryDirectory() as directory:
            file = Path(directory) / 'revision.json'
            file.write_text(json.dumps({'schemaVersion': 1, 'subtitleRevision': 'test', 'nodes': changes}), encoding='utf-8')
            COMPILER.apply_relationship_revision(sequences, [file])
        return sequences

    def test_valid_text_replacement_preserves_template_and_saved_identity(self):
        result = self.apply_fixture({'scene.1': {'originalText': '茶：{{base}}', 'text': '尝尝，{{base}}。'}})
        self.assertEqual(result[0]['nodes'][0], {'id': 'scene.1', 'kind': 'line', 'text': '尝尝，{{base}}。', 'speakerId': 'taki'})

    def test_rejects_stale_unknown_choice_blank_and_nontext_edits(self):
        invalid = [
            {'scene.1': {'originalText': '旧稿不符', 'text': '尝尝，{{base}}。'}},
            {'missing': {'originalText': '茶：{{base}}', 'text': '尝尝，{{base}}。'}},
            {'scene.choice': {'originalText': '选择', 'text': '新选择'}},
            {'scene.1': {'originalText': '茶：{{base}}', 'text': ' '}},
            {'scene.1': {'originalText': '茶：{{base}}', 'text': '尝尝，{{base}}。', 'speakerId': 'anon'}},
            {'scene.1': {'originalText': '茶：{{base}}', 'text': '尝尝，{{addon}}。'}},
        ]
        for changes in invalid:
            with self.subTest(changes=changes), self.assertRaises((AssertionError, ValueError)):
                self.apply_fixture(changes)

    def test_duplicate_revision_target_is_rejected(self):
        sequences = [{'id': 'scene', 'nodes': [{'id': 'scene.1', 'kind': 'line', 'text': '原文'}]}]
        with tempfile.TemporaryDirectory() as directory:
            files = []
            for name, old, new in [('one', '原文', '改稿'), ('two', '改稿', '又改')]:
                file = Path(directory) / (name + '.json')
                file.write_text(json.dumps({'schemaVersion': 1, 'subtitleRevision': 'test', 'nodes': {'scene.1': {'originalText': old, 'text': new}}}), encoding='utf-8')
                files.append(file)
            with self.assertRaises(AssertionError):
                COMPILER.apply_relationship_revision(sequences, files)

    def test_duplicate_key_in_one_file_is_rejected_without_overwriting_text(self):
        sequences = [{'id': 'scene', 'nodes': [{'id': 'scene.1', 'kind': 'line', 'text': 'original'}]}]
        raw = ('{"schemaVersion":1,"subtitleRevision":"test","nodes":{'
               '"scene.1":{"originalText":"original","text":"first"},'
               '"scene.1":{"originalText":"original","text":"second"}}}')
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'revision.json'
            path.write_text(raw, encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'Duplicate JSON key: scene.1'):
                COMPILER.apply_relationship_revision(sequences, [path])
        self.assertEqual(sequences[0]['nodes'][0]['text'], 'original')

    def test_full_revision_preserves_every_nontext_field_and_save_version(self):
        before = COMPILER.compile_content(include_relationship_revision=False)
        after = COMPILER.compile_content()
        self.assertNotEqual(before['sourceSha256'], after['sourceSha256'])
        changed = 0
        for old_seq, new_seq in zip(before['sequences'], after['sequences']):
            for old, new in zip(old_seq['nodes'], new_seq['nodes']):
                changed += old['text'] != new['text']
                new['text'] = old['text']
        self.assertGreater(changed, 0)
        after['sourceSha256'] = before['sourceSha256']
        self.assertEqual(before, after)


if __name__ == '__main__':
    unittest.main()
