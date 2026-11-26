"""Compile the approved screenplay offline; Unity consumes the resulting JSON only."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import copy

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'docs/narrative/霓虹茶舍_四日篇完整互动剧本_乐奈版.md'
OUTPUT = ROOT / 'Assets/NeonTeahouse/Data/four-day-narrative.json'
BEHAVIORS = Path(__file__).with_name('four-day-behaviors.json')
STAGING = Path(__file__).with_name('four-day-staging.json')
FINALE_REVISION = Path(__file__).with_name('finale-revision.json')
FIRE_EPILOGUES = Path(__file__).with_name('fire-epilogues.json')
FIRE_ENDING_VARIANTS = Path(__file__).with_name('fire-ending-variants.json')
RELATIONSHIP_REVISIONS = tuple(Path(__file__).with_name('revisions') / name for name in (
    'relationship-day1-day2.json', 'relationship-day3-day4.json', 'relationship-finales.json'))


def unique_json_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f'Duplicate JSON key: {key}')
        result[key] = value
    return result


def apply_relationship_revision(sequences, files=None):
    """Revise prose without changing IDs consumed by saves and cinematic bindings."""
    nodes = {node['id']: node for seq in sequences for node in seq['nodes']}
    applied = set()
    for path in RELATIONSHIP_REVISIONS if files is None else files:
        revision = json.loads(path.read_text(encoding='utf-8'), object_pairs_hook=unique_json_object)
        assert revision['schemaVersion'] == 1 and revision.get('subtitleRevision'), path
        assert revision['nodes'], f'Empty narrative revision: {path}'
        for identity, replacement in revision['nodes'].items():
            assert identity in nodes and identity not in applied, f'Unknown or duplicate revision: {identity}'
            node = nodes[identity]
            assert node['kind'] == 'line', f'Only dialogue/narration may be revised: {identity}'
            assert set(replacement) == {'originalText', 'text'}, f'Only text may be revised: {identity}'
            assert replacement['originalText'] == node['text'], f'Upstream prose changed: {identity}'
            text = replacement['text']
            assert isinstance(text, str) and text.strip() and text != node['text'], identity
            assert sorted(re.findall(r'\{\{.*?\}\}', text)) == sorted(re.findall(r'\{\{.*?\}\}', node['text'])), f'Template changed: {identity}'
            node['text'] = text
            applied.add(identity)



def append_fire_ending_variants(sequences):
    supplement = json.loads(FIRE_ENDING_VARIANTS.read_text(encoding='utf-8'))
    assert supplement['schemaVersion'] == 1 and supplement.get('subtitleRevision')
    changes = supplement['nodes']
    applied = set()
    for seq in sequences:
        updated = []
        for node in seq['nodes']:
            updated.append(node)
            if node['id'] not in changes:
                continue
            assert seq['id'].startswith('ending.'), node['id']
            variants = changes[node['id']]
            expected = {'partner', 'sheltered'} if node.get('outcome') == 'rescued' else {'fox', 'ashes'}
            assert set(variants) == expected, node['id']
            node['maxFinaleFlowVersion'] = 2
            for outcome, text in variants.items():
                assert isinstance(text, str) and text.strip()
                revised = copy.deepcopy(node)
                revised.update(id=node['id'] + '.v3-' + outcome, text=text, outcome=outcome,
                               minFinaleFlowVersion=3, maxFinaleFlowVersion=0)
                if outcome in {'partner', 'sheltered'}:
                    revised['guestId'] = 'tomori'
                updated.append(revised)
            applied.add(node['id'])
        seq['nodes'] = updated
    assert applied == set(changes), 'Unresolved fire ending variant'


def append_fire_epilogues(sequences):
    """Append the new four-outcome finale without rewriting existing save positions."""
    supplement = json.loads(FIRE_EPILOGUES.read_text(encoding='utf-8'))
    assert supplement['schemaVersion'] == 1
    assert supplement.get('subtitleRevision'), 'Fire epilogue subtitle revision is required'
    expected = {'epilogue.' + name for name in ['fire', 'partner', 'sheltered', 'fox', 'ashes']}
    assert {seq['id'] for seq in supplement['sequences']} == expected, 'Missing fire epilogue'
    ids = {seq['id'] for seq in sequences} | {n['id'] for seq in sequences for n in seq['nodes']}
    tags = {'idle', 'listen', 'think', 'hesitate', 'tense', 'resolve', 'warm', 'sad', 'surprised', 'farewell'}
    characters = {'taki', 'anon', 'suyo', 'eri', 'tomori', 'sakiko'}
    for seq in supplement['sequences']:
        assert seq['id'] not in ids and seq['nodes'], seq['id']
        ids.add(seq['id'])
        for index, node in enumerate(seq['nodes'], 1):
            assert node['id'] == f"{seq['id']}.{index:03d}" and node['id'] not in ids, node['id']
            ids.add(node['id'])
            assert node['kind'] == 'line' and node['text'].strip() and node['title'].strip(), node['id']
            assert node['speakerId'] in characters | {''} and node['guestId'] in characters | {''}, node['id']
            assert node['behavior']['targetId'] in characters and node['behavior']['tag'] in tags, node['id']
            assert node['context'].strip(), node['id']
        sequences.append(seq)


def apply_finale_revision(sequences):
    """Replace subtitles only, keeping the approved IDs, conditions and performances."""
    revision = json.loads(FINALE_REVISION.read_text(encoding='utf-8'))
    assert revision['schemaVersion'] == 1
    assert revision.get('subtitleRevision'), 'Finale subtitle revision is required'
    expected = {f'{kind}.{ending}' for kind in ['decision', 'ending']
                for ending in ['keep-light', 'old-aroma', 'quiet-light']}
    selected = [s for s in sequences if s['id'] in expected]
    assert {s['id'] for s in selected} == expected, 'Missing finale sequence'
    ids = {node['id'] for sequence in selected for node in sequence['nodes']}
    assert set(revision['nodes']) == ids, 'Finale revisions must cover every existing decision/ending node exactly'
    for sequence in selected:
        for node in sequence['nodes']:
            replacement = revision['nodes'][node['id']]
            assert set(replacement) == {'text', 'title'}, 'Only finale text/title may be revised'
            assert all(isinstance(value, str) and value.strip() for value in replacement.values()), node['id']
            node.update(replacement)


def apply_behaviors(sequences):
    directions = json.loads(BEHAVIORS.read_text(encoding='utf-8'))
    assert directions['schemaVersion'] == 1
    tags = {'idle', 'listen', 'think', 'hesitate', 'tense', 'resolve', 'warm', 'sad', 'surprised', 'farewell'}
    characters = {'taki', 'anon', 'suyo', 'eri', 'tomori', 'sakiko'}
    ids = {n['id'] for s in sequences for n in s['nodes']}
    scene_ids = {s['id'] + '::' + n.get('title', '') for s in sequences for n in s['nodes']}
    assert set(directions['sequences']) == {s['id'] for s in sequences}, 'Stale sequence directions'
    assert set(directions['scenes']) <= scene_ids, 'Stale scene directions'
    assert set(directions.get('guests', {})) <= scene_ids, 'Stale guest directions'
    assert set(directions['nodes']) <= ids, 'Stale beat directions'
    assert set(directions.get('directions', {})) <= ids, 'Stale targeted directions'
    choice_ids = set()
    for seq in sequences:
        for node in seq['nodes']:
            scene_key = seq['id'] + '::' + node.get('title', '')
            if scene_key in directions.get('guests', {}):
                node['guestId'] = directions['guests'][scene_key]
            tag = directions['nodes'].get(node['id'], directions['scenes'].get(
                seq['id'] + '::' + node.get('title', ''), directions['sequences'][seq['id']]))
            assert tag in tags, tag
            if node.get('speakerId'):
                node['behavior'] = dict(targetId=node['speakerId'], tag=tag)
            if node['id'] in directions.get('directions', {}):
                cue = directions['directions'][node['id']]
                assert cue['targetId'] in characters and cue['tag'] in tags, cue
                node['behavior'] = cue
            if node['kind'] == 'choice':
                choice_ids.add(node['id'])
                reactions = directions['choices'][node['id']]
                assert set(reactions) == {o['id'] for o in node['options']}, node['id']
                node['behavior'] = dict(targetId='taki', tag='think')
                for option in node['options']:
                    cue = reactions[option['id']]
                    assert cue['targetId'] in characters and cue['tag'] in tags, cue
                    option['behavior'] = cue
    assert set(directions['choices']) == choice_ids, 'Stale choice reactions'


def compile_content(include_relationship_revision=True):
    staging = json.loads(STAGING.read_text(encoding='utf-8'))
    assert staging['schemaVersion'] == 1
    staging_markers = staging['markers']
    used_staging = set()
    source = SOURCE.read_text(encoding='utf-8')
    body = source.split('## 序章', 1)[1].split('## 附录一', 1)[0]
    body = '## 序章' + body
    legacy = [json.loads((ROOT / f'Assets/NeonTeahouse/Data/day{d}.json').read_text(encoding='utf-8-sig')) for d in range(1, 5)]
    sections = re.split(r'(?=^## (?!#))', body, flags=re.M)
    sections = [s for s in sections if s.strip()]
    assert len(sections) == 9, len(sections)
    sequences = []
    seen_ids = set()
    all_markers = set()
    choice_counter = 0

    def split_before(text, marker):
        pos = text.index(marker)
        return text[:pos], text[pos:]

    def scenes(text):
        chunks = re.split(r'(?=^### )', text, flags=re.M)
        return [x for x in chunks if x.startswith('### ')]

    def sequence(seq_id, text, day):
        nonlocal choice_counter
        nodes = []
        grade = ''; flag = ''; equals = ''; outcome = ''; local = ''; option = ''
        context = '当下 · 茶舍'
        customer = legacy[day - 1]['customer']['id'] if day else ''
        guest = customer if seq_id.split('.')[-1] in ['observation', 'conversation', 'pre-brew', 'post-tea', 'departure'] else ''
        grade_entry = None
        grade_guests = {}
        choice_entry = None
        title = {'conversation':'桌边交谈','observation':'查看旧物','pre-brew':'先把水烧开',
                 'post-tea':'茶后的回应','before-journal':'灯下整理','after-journal':'今日手记'}.get(seq_id.split('.')[-1], '茶舍记事')
        pending_choice = None
        branch_choice = None
        serials = {}
        def node_id(kind, value):
            digest = hashlib.sha256((kind + value).encode()).hexdigest()[:12]
            serials[digest] = serials.get(digest, 0) + 1
            result = f'{seq_id}.{digest}.{serials[digest]}'
            assert result not in seen_ids, result
            seen_ids.add(result)
            return result
        def add_line(speaker, text, speaker_id='', identity_text=None):
            nonlocal guest
            if not text: return
            if speaker_id and speaker_id != 'taki': guest = speaker_id
            nodes.append(dict(id=node_id('line', speaker + (text if identity_text is None else identity_text)), kind='line', speaker=speaker,
                              speakerId=speaker_id, guestId=guest, text=text, context=context, title=title,
                              grades=grade, whenFlag=flag, whenEquals=equals,
                              whenChoice=local, whenOption=option, outcome=outcome))
        for raw in text.splitlines():
            line = raw.strip()
            if not line: continue
            if line.startswith('#'):
                title = line.lstrip('# ').strip()
                grade_entry = None
                continue
            if line.startswith('【'):
                marker = line[1:-1]
                all_markers.add(marker)
                if marker.startswith('玩家选择 '):
                    letter, label = re.match(r'玩家选择 ([AB])，(.*?)[。]?$', marker).groups()
                    if letter == 'A':
                        choice_entry = (context, guest)
                        choice_counter += 1
                        gid = f'{seq_id}.choice-{choice_counter}'
                        pending_choice = dict(id=gid, kind='choice', text='请选择立希的回应', context=context,
                                              title=title, guestId=guest, options=[], grades=grade, whenFlag=flag,
                                              whenEquals=equals, outcome=outcome)
                        nodes.append(pending_choice)
                        branch_choice = gid
                    else:
                        context, guest = choice_entry
                    assert pending_choice is not None
                    scope = 'local'; old = None
                    if day and ((day == 1 and seq_id.endswith('conversation')) or
                                (day == 2 and seq_id.endswith('post-tea')) or
                                (day in [3, 4] and seq_id.endswith('conversation'))):
                        scope = 'conversation'
                        old = legacy[day - 1]['conversation']['choices'][ord(letter) - 65]
                    elif day == 4 and seq_id.endswith('post-tea'):
                        scope = 'post-tea'
                        old = legacy[3]['conversation']['postTeaChoices'][ord(letter) - 65]
                    oid = old['id'] if old else letter.lower()
                    pending_choice['options'].append(dict(id=oid, label=label.rstrip('。'), scope=scope))
                    local = branch_choice; option = oid
                    flag = equals = ''
                elif '汇合' in marker:
                    grade = flag = equals = local = option = outcome = ''
                    pending_choice = None
                    choice_entry = grade_entry = None
                    grade_guests = {}
                    if '回到当下' in marker:
                        context = '当下 · 茶舍'; guest = legacy[day-1]['customer']['id'] if day else ''
                elif re.match(r'[ABC](?: 或 C)? 级', marker) or marker.startswith('若为 '):
                    # Restore the shared entry, never the final scene of the previous branch.
                    if grade_entry is None:
                        grade_entry = (context, guest, grade_guests.copy())
                    context, guest, grade_guests = grade_entry
                    grade = ''.join(re.findall(r'[ABC]', marker))
                    if grade in grade_guests: guest = grade_guests[grade]
                    flag = equals = local = option = ''
                elif marker.startswith('若'):
                    grade = local = option = ''
                    if '序章收起杯子' in marker or '序章倒扣留着' in marker:
                        local = 'prologue.cup'; option = 'a' if '收起' in marker else 'b'
                        flag = equals = ''
                    elif '第一日并列' in marker: flag, equals = 'day1_preservation', 'variants'
                    elif '第一日先保留' in marker: flag, equals = 'day1_preservation', 'consent'
                    elif '由立希保管' in marker or '立希保管' in marker: flag, equals = 'letter_status', 'kept'
                    elif '可撤回暂存' in marker: flag, equals = 'letter_status', 'waiting'
                    elif '争执已解开' in marker: flag, equals = 'tomori_resolved', 'true'
                    elif '争执尚未解开' in marker: grade = 'BC'; flag = equals = ''
                    elif '第三日先核签字' in marker: flag, equals = 'tomori_accountability', 'true'
                    elif '第三日先核拒绝' in marker: flag, equals = 'tomori_consent_focus', 'true'
                    elif '暂不原谅' in marker: flag, equals = 'sakiko_stance', 'not_yet'
                    elif '愿意尝试' in marker: flag, equals = 'sakiko_stance', 'trying'
                    elif '高松灯获救' in marker: outcome = 'rescued'; flag = equals = ''
                    elif '高松灯失联' in marker: outcome = 'missing'; flag = equals = ''
                    else: raise ValueError('Unmapped conditional: ' + marker)
                elif marker in staging_markers:
                    direction = staging_markers[marker]
                    used_staging.add(marker)
                    context = direction['context']
                    guest = customer if direction['guestId'] == '$customer' else direction['guestId']
                    grade_guests = direction.get('gradeGuests', {})
                    if 'transitionText' in direction:
                        # Retain IDs already used in saves, while removing production wording.
                        add_line('旁白', direction['transitionText'], identity_text=marker)
                elif marker.startswith(('过去', '当下', '同一夜', '回到当下', '转场')):
                    raise ValueError('Scene transition needs explicit staging: ' + marker)
                elif marker.startswith('具体失败原因'):
                    add_line('旁白', '记起的接口和路线仍有几处对不上。立希核过一遍，又换了一条接应路。')
                    nodes[-1]['missingAny'] = ['memory']
                    add_line('旁白', '高松灯外发的材料里没有充分的本人撤离约定。立希先沿外围节点追查。')
                    nodes[-1]['missingAny'] = ['understanding', 'agreement']
                elif marker.startswith('进入') or marker.startswith('随后') or marker.startswith('全剧') or marker.endswith('结束。'):
                    pass
                elif marker.startswith('玩家保存') or marker.startswith('玩家写下') or marker.startswith('玩家完成') or marker.startswith('面对天亮'):
                    pass
                else:
                    # Physical direction/check remains readable action, not production metadata.
                    add_line('旁白', re.sub(r'^玩家(?:可以)?', '', marker))
                continue
            match = re.match(r'\*\*(.*?)\*\*\s*(.*)', line)
            if match:
                speaker, words = match.groups()
                sid = {'椎名立希':'taki','千早爱音':'anon','长崎素世':'suyo','乐奈':'eri',
                       '高松灯':'tomori','丰川祥子':'sakiko'}.get(speaker, '')
                add_line(speaker, words, sid)
            else:
                if seq_id == 'epilogue.missing' and line.startswith('立希沿后室寻找，有的扣带记起来了'):
                    continue  # The following authored direction selects the actual missing prerequisite.
                add_line('旁白', line)
        assert nodes, seq_id
        for n in nodes:
            if n['kind'] == 'choice': assert len(n['options']) == 2, n
        sequences.append(dict(id=seq_id, nodes=nodes))

    days = []
    for day in range(1, 5):
        ss = scenes(sections[day])
        pre, post = split_before(ss[3 if day < 3 else 4], '【A 级反馈。】')
        if day == 1:
            obs, conv = split_before(ss[1], '【玩家选择 A，')
            parts = dict(opening=sections[0] + ss[0], observation=obs, conversation=conv + ss[2],
                         **{'pre-brew':pre, 'post-tea':post + ss[4] + ss[5], 'departure':ss[6]})
        elif day == 2:
            obs, conv = split_before(ss[2], '**椎名立希**　“这份也要送？”')
            parts = dict(opening=ss[0] + ss[1], observation=obs, conversation=conv,
                         **{'pre-brew':pre, 'post-tea':post + ss[4] + ss[5], 'departure':ss[6]})
        elif day == 3:
            obs, conv = split_before(ss[2], '【玩家选择 A，')
            parts = dict(opening=ss[0] + ss[1], observation=obs, conversation=conv + ss[3],
                         **{'pre-brew':pre, 'post-tea':post + ss[5] + ss[6], 'departure':ss[7]})
        else:
            parts = dict(opening=ss[0] + ss[1], observation=ss[3], conversation=ss[2],
                         **{'pre-brew':pre, 'post-tea':post + ss[5] + ss[6], 'departure':ss[7]})
        journal = ss[-1].split('【面对天亮。', 1)[0]
        save_marker = next(x for x in journal.splitlines() if x.startswith('【玩家') and ('保存' in x) and not x.startswith('【玩家写下自己的记录')) if day != 1 else '【玩家写下自己的记录。保存后，当日记录锁定。】'
        before, after = split_before(journal, save_marker)
        parts['before-journal'], parts['after-journal'] = before, after
        for stage, text in parts.items(): sequence(f'day{day}.{stage}', text, day)
        days.append(dict(day=day, title=sections[day].splitlines()[0].lstrip('# '), customerId=legacy[day-1]['customer']['id'],
                         choices=legacy[day-1]['conversation']['choices'],
                         feedback=legacy[day-1]['teaProfile']['gradeFeedback']))
    tail = scenes(sections[5])
    for name, text in zip(['epilogue.common','epilogue.rescued','epilogue.missing'], tail): sequence(name, text, 0)
    decisions = re.findall(r'【选择(留灯|旧香|静灯)[^】]*】(.*?)(?=【选择|【三种长期|\Z)', sections[4], re.S)
    assert len(decisions) == 3
    for name, text in decisions:
        sequence('decision.' + {'留灯':'keep-light','旧香':'old-aroma','静灯':'quiet-light'}[name], text, 0)
    for name, text in zip(['keep-light','old-aroma','quiet-light'], sections[6:]): sequence('ending.'+name, text, 0)
    # Stable local key used by both the prologue cup choice and its later callback.
    cup = [n for n in sequences[0]['nodes'] if n['kind'] == 'choice'][1]
    old_id = cup['id']; cup['id'] = 'prologue.cup'
    for seq in sequences:
        for node in seq['nodes']:
            if node.get('whenChoice') == old_id: node['whenChoice'] = 'prologue.cup'
    def normalize_flags(value):
        if isinstance(value, dict):
            return {k: ({n: str(v).lower() if isinstance(v, bool) else v for n,v in item.items()}
                        if k == 'flags' and isinstance(item,dict) else normalize_flags(item)) for k,item in value.items()}
        if isinstance(value,list): return [normalize_flags(x) for x in value]
        return value
    assert used_staging == set(staging_markers), 'Stale scene transition directions'
    apply_behaviors(sequences)
    apply_finale_revision(sequences)
    append_fire_epilogues(sequences)
    append_fire_ending_variants(sequences)
    revision_sources = ''
    if include_relationship_revision:
        apply_relationship_revision(sequences)
        revision_sources = ''.join('\n' + path.read_text(encoding='utf-8') for path in RELATIONSHIP_REVISIONS)
    return dict(schemaVersion=1, revision='rana-four-days-20261019-v1',
                sourceSha256=hashlib.sha256((source + '\n' + FINALE_REVISION.read_text(encoding='utf-8') +
                    '\n' + FIRE_EPILOGUES.read_text(encoding='utf-8') + '\n' + FIRE_ENDING_VARIANTS.read_text(encoding='utf-8') + revision_sources).encode()).hexdigest(), days=normalize_flags(days),
                endings=[dict(id=x,label=y) for x,y in zip(['keep-light','old-aroma','quiet-light'],['留灯','旧香','静灯'])],
                sequences=sequences)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(); parser.add_argument('--check', action='store_true'); args=parser.parse_args()
    data=compile_content(); result=json.dumps(data,ensure_ascii=False,indent=2)+'\n'
    if args.check:
        assert OUTPUT.read_text(encoding='utf-8') == result, 'Generated narrative content is stale'
    else:
        OUTPUT.write_text(result,encoding='utf-8')
    print(json.dumps({'sequences':len(data['sequences']),'nodes':sum(len(x['nodes']) for x in data['sequences']),
                      'revision':data['revision'],'check':args.check},ensure_ascii=False))
