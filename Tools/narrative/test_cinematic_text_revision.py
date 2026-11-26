"""Subtitle changes must preserve cinematic boundaries, resources, and voice identity."""
import copy
import importlib.util
import json
import unittest
from pathlib import Path

SPEC = importlib.util.spec_from_file_location('cinematic_builder', Path(__file__).with_name('build-cinematic-bindings.py'))
BUILDER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(BUILDER)


class CinematicTextRevisionTests(unittest.TestCase):
    def fixture(self, audio_id=0):
        text = ('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\n'
                'MonoBehaviour:\n  narrativeRevision: compatible\n  cues:\n'
                '  - id: cg\n    sequenceId: scene\n    startNodeId: scene.1\n'
                '    endNodeId: scene.2\n    grade: ""\n    outcome: ""\n'
                '    illustration: {fileID: 21300000, guid: preserved-image, type: 3}\n'
                '    video: {fileID: 32900000, guid: preserved-video, type: 3}\n'
                '  voices:\n  - id: voice\n    nodeId: scene.1\n    speakerId: taki\n'
                '    expectedText: "old \\"quote\\"\n      line\\\\path"\n'
                '    audio: {fileID: AUDIO_ID, guid: preserved-audio, type: 3}\n')
        text = text.replace('AUDIO_ID', str(audio_id)).replace('\n', '\r\n')
        bindings = {
            'narrativeRevision': 'compatible',
            'cues': [{'id': 'cg', 'sequenceId': 'scene', 'startNodeId': 'scene.1',
                      'endNodeId': 'scene.2', 'grade': '', 'outcome': ''}],
            'voices': [{'id': 'voice', 'nodeId': 'scene.1', 'speakerId': 'taki',
                        'expectedText': '新句子："引号"，路径\\保留。\n第二行'}],
        }
        return text, bindings

    def test_rewording_every_line_preserves_cue_ranges_and_voice_ids(self):
        baseline = BUILDER.baseline_content()
        revised = copy.deepcopy(baseline)
        for sequence in revised['sequences']:
            for node in sequence['nodes']:
                if node['kind'] == 'line':
                    node['text'] = 'Revised: ' + node['text']
        old = BUILDER.build_bindings(baseline, baseline)
        new = BUILDER.build_bindings(revised, baseline)
        self.assertEqual(old['cues'], new['cues'])
        self.assertEqual(old['narrativeRevision'], new['narrativeRevision'])
        self.assertEqual([{k: v for k, v in x.items() if k != 'expectedText'} for x in old['voices']],
                         [{k: v for k, v in x.items() if k != 'expectedText'} for x in new['voices']])
        nodes = {n['id']: n for s in revised['sequences'] for n in s['nodes']}
        self.assertTrue(all(v['expectedText'] == nodes[v['nodeId']]['text'] for v in new['voices']))

    def test_multiline_quoted_text_preserves_every_other_byte_and_resource(self):
        text, bindings = self.fixture()
        fields = BUILDER.catalog_voice_fields(text, bindings)
        self.assertEqual(fields[0][1], 'old "quote" line\\path')
        updated, changed = BUILDER.render_catalog_text(text, bindings)
        self.assertEqual(changed, ['voice'])
        _, _, start, end, _ = fields[0]
        expected = text[:start] + json.dumps(bindings['voices'][0]['expectedText'], ensure_ascii=True) + text[end:]
        self.assertEqual(updated.encode('utf-8'), expected.encode('utf-8'))
        self.assertEqual(BUILDER.render_catalog_text(updated, bindings), (updated, []))

    def test_bound_audio_rejects_changed_text(self):
        text, bindings = self.fixture(audio_id=8300000)
        with self.assertRaisesRegex(ValueError, 'Changed text has bound audio.*voice'):
            BUILDER.render_catalog_text(text, bindings)
        bindings['voices'][0]['expectedText'] = 'old "quote" line\\path'
        self.assertEqual(BUILDER.render_catalog_text(text, bindings), (text, []))

    def test_unterminated_quote_and_wrong_identity_are_rejected(self):
        import yaml
        text, bindings = self.fixture()
        with self.assertRaises(yaml.YAMLError):
            BUILDER.render_catalog_text(text.replace('line\\\\path"', 'line\\\\path'), bindings)
        with self.assertRaisesRegex(AssertionError, 'voice identity mismatch'):
            BUILDER.render_catalog_text(text.replace('nodeId: scene.1', 'nodeId: scene.missing'), bindings)
        with self.assertRaisesRegex(AssertionError, 'cue identity/range mismatch'):
            BUILDER.render_catalog_text(text.replace('endNodeId: scene.2', 'endNodeId: scene.3'), bindings)

    def test_current_catalog_slots_and_resources_accept_text_only_sync(self):
        bindings = BUILDER.build_bindings()
        text = BUILDER.CATALOG.read_bytes().decode('utf-8')
        updated, _ = BUILDER.render_catalog_text(text, bindings)
        fields = BUILDER.catalog_voice_fields(updated, bindings)
        self.assertEqual(len(fields), len(bindings['voices']))
        self.assertTrue(all(expected['expectedText'] == actual for expected, actual, _, _, _ in fields))


if __name__ == '__main__':
    unittest.main()
