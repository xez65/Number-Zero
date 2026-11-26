'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const vm = require('node:vm');

const { exportDay1 } = require('./export-day1-content.cjs');

const repoRoot = path.resolve(__dirname, '..', '..');
const canonicalStoryPath = path.join(repoRoot, '长安夜话demo', 'data', 'story.js');
const canonicalTeaPath = path.join(repoRoot, '长安夜话demo', 'data', 'tea.json');

function toPlain(value) {
  return JSON.parse(JSON.stringify(value));
}

function readCanonicalStory() {
  const context = { window: {} };
  vm.createContext(context);
  vm.runInContext(fs.readFileSync(canonicalStoryPath, 'utf8'), context, {
    filename: canonicalStoryPath
  });
  return toPlain(context.window.NeonTeahouseStory);
}

function readCanonicalTea() {
  return JSON.parse(fs.readFileSync(canonicalTeaPath, 'utf8'));
}

function makeTemporaryDirectory(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'neon-day1-'));
  t.after(() => {
    fs.rmSync(directory, { recursive: true, force: true });
    assert.equal(fs.existsSync(directory), false, `temporary directory was not removed: ${directory}`);
  });
  return directory;
}

function writeStoryFixture(directory, story) {
  const storyPath = path.join(directory, 'story.js');
  fs.writeFileSync(
    storyPath,
    `window.NeonTeahouseStory = ${JSON.stringify(story)};\n`,
    'utf8'
  );
  return storyPath;
}

function writeExecutableStoryFixture(directory, story) {
  const storyPath = path.join(directory, 'executable-story.js');
  const serializedStory = JSON.stringify(JSON.stringify(story));
  fs.writeFileSync(
    storyPath,
    [
      "if (typeof require !== 'undefined' || typeof process !== 'undefined') {",
      "  throw new Error('story source received Node host APIs');",
      '}',
      `const executableStory = JSON.parse(${serializedStory});`,
      'window.NeonTeahouseStory = executableStory;',
      ''
    ].join('\n'),
    'utf8'
  );
  return storyPath;
}

function writeTeaFixture(directory, tea) {
  const teaPath = path.join(directory, 'tea.json');
  fs.writeFileSync(teaPath, `${JSON.stringify(tea)}\n`, 'utf8');
  return teaPath;
}

function fixtureOptions(t, { mutateStory, mutateTea } = {}) {
  const directory = makeTemporaryDirectory(t);
  const story = readCanonicalStory();
  const tea = readCanonicalTea();
  mutateStory?.(story);
  mutateTea?.(tea);
  return {
    storyPath: writeStoryFixture(directory, story),
    teaPath: writeTeaFixture(directory, tea),
    outputDirectory: path.join(directory, 'output')
  };
}

function seedOutputSentinels(outputDirectory) {
  const sentinels = [
    [path.join(outputDirectory, 'day1.json'), Buffer.from('existing-day\n')],
    [path.join(outputDirectory, 'tea.json'), Buffer.from('existing-tea\n')]
  ];
  fs.mkdirSync(outputDirectory, { recursive: true });
  sentinels.forEach(([filePath, bytes]) => fs.writeFileSync(filePath, bytes));
  return () => {
    sentinels.forEach(([filePath, bytes]) => assert.deepEqual(fs.readFileSync(filePath), bytes));
  };
}

for (const day of [2, 3, 4]) {
  test(`exports Day ${day} from executable source without touching Day1 or tea`, (t) => {
    const directory = makeTemporaryDirectory(t);
    const story = readCanonicalStory();
    const outputDirectory = path.join(directory, 'output');
    const unchanged = seedOutputSentinels(outputDirectory);
    const result = exportDay1({ day, storyPath: writeExecutableStoryFixture(directory, story), outputDirectory });
    assert.equal(path.basename(result.dayOutputPath), `day${day}.json`);
    unchanged();
    const actual = JSON.parse(fs.readFileSync(result.dayOutputPath, 'utf8'));
    const expected = story.days[day];
    assert.deepEqual(actual.prologue, []);
    assert.deepEqual(actual.customer, story.characters[expected.customerId]);
    for (const key of ['title', 'art', 'historicalAnchor', 'introLines', 'observation', 'departureLines', 'backroom', 'supportingBeatLines', 'postConversationLines', 'departureVariants', 'identityRevealLines', 'gate']) {
      assert.deepEqual(actual[key], expected[key], key);
    }
    assert.deepEqual(actual.teaProfile.targetAttributes, expected.teaProfile.targetAttributes);
    assert.deepEqual(actual.teaProfile.gradeFeedback, expected.teaProfile.gradeFeedback);
    assert.deepEqual(actual.teaProfile.feedbackVariants, expected.teaProfile.feedbackVariants);
    assert.equal(actual.teaProfile.grading.cRules.length, [0, 4, 2, 3, 3][day]);
    assert.equal(actual.teaProfile.grading.bRules.length, day === 4 ? 3 : 2);
    const conversation = toPlain(expected.conversation);
    conversation.postTeaChoices?.forEach(choice => { choice.understandingGain ??= 0; choice.facts ??= []; });
    assert.deepEqual(actual.conversation, conversation);
    const bytes = fs.readFileSync(result.dayOutputPath);
    exportDay1({ day, storyPath: writeExecutableStoryFixture(directory, story), outputDirectory });
    assert.deepEqual(fs.readFileSync(result.dayOutputPath), bytes);
  });
}

test('rejects unsupported day before changing output', (t) => {
  const options = fixtureOptions(t);
  const unchanged = seedOutputSentinels(options.outputDirectory);
  for (const day of [0, 5, 2.5, '2']) assert.throws(() => exportDay1({ ...options, day }), /day/);
  unchanged();
});

const malformedLaterCases = [
  ['unknown choice flag', 3, d => { d.conversation.choices[0].flags = { typo: true }; }],
  ['numeric feedback flag', 3, d => { d.teaProfile.gradeFeedback.A.flags.tomori_resolved = 1; }],
  ['invalid conditional equals', 4, d => { d.teaProfile.feedbackVariants[0].when.equals = 1; }],
  ['flattened condition', 2, d => { d.supportingBeatLines[0].whenFlag = 'letter_status'; }],
  ['missing ordinary gain', 4, d => { delete d.conversation.choices[0].understandingGain; }],
  ['null post-tea facts', 4, d => { d.conversation.postTeaChoices[0].facts = null; }],
  ['wrong grade count', 3, d => { d.teaProfile.grading.cRules.pop(); }],
  ['unknown target attribute', 2, d => { d.teaProfile.targetAttributes.typo = 2; }],
  ['missing target attribute', 3, d => { delete d.teaProfile.targetAttributes.sweet; }],
  ['duplicate post-tea choice', 4, d => { d.conversation.postTeaChoices[1].id = d.conversation.postTeaChoices[0].id; }]
];
for (const [label, day, mutate] of malformedLaterCases) {
  test(`rejects ${label} without writing selected output`, t => {
    const options = fixtureOptions(t, { mutateStory(story) { mutate(story.days[day]); } });
    const unchanged = seedOutputSentinels(options.outputDirectory);
    assert.throws(() => exportDay1({ ...options, day }), /Invalid story source/);
    unchanged();
    assert.equal(fs.existsSync(path.join(options.outputDirectory, `day${day}.json`)), false);
  });
}

const exactCountCases = [
  {
    label: 'story.prologue',
    source: 'story',
    expectedCount: 4,
    mutateStory(story) {
      story.prologue.pop();
    }
  },
  {
    label: 'Day 1 introLines',
    source: 'story',
    expectedCount: 5,
    mutateStory(story) {
      story.days[1].introLines.pop();
    }
  },
  {
    label: 'Day 1 conversation.previewLines',
    source: 'story',
    expectedCount: 3,
    mutateStory(story) {
      story.days[1].conversation.previewLines.pop();
    }
  },
  {
    label: 'Day 1 conversation.choices',
    source: 'story',
    expectedCount: 2,
    mutateStory(story) {
      story.days[1].conversation.choices.pop();
    }
  },
  {
    label: 'Day 1 teaProfile.grading.cRules',
    source: 'story',
    expectedCount: 4,
    mutateStory(story) {
      story.days[1].teaProfile.grading.cRules.pop();
    }
  },
  {
    label: 'Day 1 teaProfile.grading.bRules',
    source: 'story',
    expectedCount: 2,
    mutateStory(story) {
      story.days[1].teaProfile.grading.bRules.pop();
    }
  },
  {
    label: 'tea.bases',
    source: 'tea',
    expectedCount: 4,
    mutateTea(tea) {
      tea.bases.pop();
    }
  },
  {
    label: 'tea.addons',
    source: 'tea',
    expectedCount: 4,
    mutateTea(tea) {
      tea.addons.pop();
    }
  },
  {
    label: 'tea.temperaturePoints',
    source: 'tea',
    expectedCount: 3,
    mutateTea(tea) {
      delete tea.temperature['90'];
    }
  },
  {
    label: 'tea.steepPoints',
    source: 'tea',
    expectedCount: 3,
    mutateTea(tea) {
      delete tea.steep['90'];
    }
  }
];

test('exports the complete canonical Day 1 slice without hand-copied text', (t) => {
  const outputDirectory = makeTemporaryDirectory(t);
  exportDay1({
    storyPath: canonicalStoryPath,
    teaPath: canonicalTeaPath,
    outputDirectory
  });

  assert.deepEqual(fs.readFileSync(path.join(outputDirectory, 'day1.json')),
    fs.readFileSync(path.join(repoRoot, 'Assets', 'NeonTeahouse', 'Data', 'day1.json')));
  const day1 = JSON.parse(fs.readFileSync(path.join(outputDirectory, 'day1.json'), 'utf8'));
  const tea = JSON.parse(fs.readFileSync(path.join(outputDirectory, 'tea.json'), 'utf8'));
  const storySource = readCanonicalStory();
  const daySource = storySource.days[1];
  const customerSource = storySource.characters[daySource.customerId];
  const teaSource = readCanonicalTea();

  assert.equal(day1.schemaVersion, 1);
  assert.equal(day1.storyVersion, storySource.version);
  assert.equal(day1.saveSchemaVersion, storySource.saveSchemaVersion);
  assert.equal(day1.prologue.length, 4);
  assert.equal(day1.introLines.length, 5);
  assert.equal(day1.conversation.previewLines.length, 3);
  assert.equal(day1.conversation.choices.length, 2);
  assert.equal(day1.customer.id, 'suyo');
  assert.deepEqual(day1.teaProfile.ideal, {
    base: 'white',
    addon: 'osmanthus',
    temperature: [70, 82],
    steep: [30, 55]
  });
  assert.equal(day1.teaProfile.grading.cRules.length, 4);
  assert.equal(day1.teaProfile.grading.bRules.length, 2);
  assert.equal(tea.bases.length, 4);
  assert.equal(tea.addons.length, 4);
  assert.equal(tea.temperaturePoints.length, 3);
  assert.equal(tea.steepPoints.length, 3);

  assert.deepEqual(day1.prologue, storySource.prologue);
  assert.deepEqual(day1.customer, customerSource);
  assert.equal(day1.title, daySource.title);
  assert.equal(day1.subtitle, daySource.subtitle);
  assert.equal(day1.location, daySource.location);
  assert.equal(day1.clock, daySource.clock);
  assert.equal(day1.description, daySource.description);
  assert.deepEqual(day1.art, daySource.art);
  assert.deepEqual(day1.historicalAnchor, daySource.historicalAnchor);
  assert.equal(day1.historicalAnchor.boundary, daySource.historicalAnchor.boundary);
  assert.deepEqual(day1.introLines, daySource.introLines);
  assert.equal(day1.clue, daySource.clue);
  assert.deepEqual(day1.observation, daySource.observation);
  assert.deepEqual(day1.conversation, daySource.conversation);
  assert.deepEqual(day1.departureLines, daySource.departureLines);
  assert.deepEqual(day1.backroom, daySource.backroom);
  assert.equal(day1.teaProfile.gradeFeedback.A.text, daySource.teaProfile.gradeFeedback.A.text);
  const { grading: sourceGrading, ...sourceProfile } = daySource.teaProfile;
  const { grading: outputGrading, ...outputProfile } = day1.teaProfile;
  assert.deepEqual(outputProfile, sourceProfile);
  assert.ok(sourceGrading);
  assert.ok(outputGrading);

  assert.deepEqual(day1.teaProfile.grading.cRules[0], {
    bases: [],
    addons: [],
    minTemperature: 83,
    minSteep: -1,
    minAttributes: [],
    maxAttributes: []
  });
  assert.deepEqual(day1.teaProfile.grading.cRules[2].minAttributes, [
    { id: 'focus', value: 60 }
  ]);
  assert.deepEqual(day1.teaProfile.grading.bRules[0].maxAttributes, [
    { id: 'focus', value: 59 },
    { id: 'bitter', value: 24 }
  ]);

  assert.deepEqual(tea.bases, teaSource.bases);
  assert.deepEqual(tea.addons, teaSource.addons);
  assert.deepEqual(tea.recipes, teaSource.recipes);
  assert.deepEqual(tea.temperaturePoints, [
    { value: 70, name: teaSource.temperature['70'].name, attributes: teaSource.temperature['70'].modifier },
    { value: 80, name: teaSource.temperature['80'].name, attributes: teaSource.temperature['80'].modifier },
    { value: 90, name: teaSource.temperature['90'].name, attributes: teaSource.temperature['90'].modifier }
  ]);
  assert.deepEqual(tea.steepPoints, [
    { value: 30, name: teaSource.steep['30'].name, attributes: teaSource.steep['30'].modifier },
    { value: 60, name: teaSource.steep['60'].name, attributes: teaSource.steep['60'].modifier },
    { value: 90, name: teaSource.steep['90'].name, attributes: teaSource.steep['90'].modifier }
  ]);
});

test('regenerates byte-for-byte deterministic JSON', (t) => {
  const outputDirectory = makeTemporaryDirectory(t);
  const options = {
    storyPath: canonicalStoryPath,
    teaPath: canonicalTeaPath,
    outputDirectory
  };

  exportDay1(options);
  const firstDay = fs.readFileSync(path.join(outputDirectory, 'day1.json'), 'utf8');
  const firstTea = fs.readFileSync(path.join(outputDirectory, 'tea.json'), 'utf8');
  exportDay1(options);

  assert.equal(fs.readFileSync(path.join(outputDirectory, 'day1.json'), 'utf8'), firstDay);
  assert.equal(fs.readFileSync(path.join(outputDirectory, 'tea.json'), 'utf8'), firstTea);
});

test('evaluates executable story JavaScript without exposing Node host APIs', (t) => {
  const directory = makeTemporaryDirectory(t);
  const outputDirectory = path.join(directory, 'output');
  const story = readCanonicalStory();

  exportDay1({
    storyPath: writeExecutableStoryFixture(directory, story),
    teaPath: canonicalTeaPath,
    outputDirectory
  });

  const day1 = JSON.parse(fs.readFileSync(path.join(outputDirectory, 'day1.json'), 'utf8'));
  assert.equal(day1.title, story.days[1].title);
  assert.deepEqual(day1.prologue, story.prologue);
});

test('reports a missing Day 1 before attempting to read its customer', (t) => {
  const options = fixtureOptions(t, {
    mutateStory(story) {
      delete story.days[1];
    }
  });

  assert.throws(
    () => exportDay1(options),
    { message: 'Invalid story source: Day 1 is missing' }
  );
});

test('reports a missing Day 1 customer clearly', (t) => {
  const options = fixtureOptions(t, {
    mutateStory(story) {
      delete story.characters.suyo;
    }
  });

  assert.throws(
    () => exportDay1(options),
    { message: 'Invalid story source: customer "suyo" is missing' }
  );
});

for (const {
  label,
  source,
  expectedCount,
  mutateStory,
  mutateTea
} of exactCountCases) {
  test(`rejects a shortened ${label} without overwriting outputs`, (t) => {
    const options = fixtureOptions(t, { mutateStory, mutateTea });
    const assertOutputsPreserved = seedOutputSentinels(options.outputDirectory);

    assert.throws(
      () => exportDay1(options),
      {
        message: `Invalid ${source} source: ${label} must contain exactly ${expectedCount} entries (received ${expectedCount - 1})`
      }
    );
    assertOutputsPreserved();
  });
}

test('rejects malformed required story structures without overwriting outputs', (t) => {
  const options = fixtureOptions(t, {
    mutateStory(story) {
      story.days[1].conversation.previewLines = 'not-an-array';
    }
  });
  const assertOutputsPreserved = seedOutputSentinels(options.outputDirectory);

  assert.throws(
    () => exportDay1(options),
    { message: 'Invalid story source: Day 1 conversation.previewLines must be an array' }
  );
  assertOutputsPreserved();
});

test('rejects malformed tea point structures clearly', (t) => {
  const options = fixtureOptions(t, {
    mutateTea(tea) {
      tea.temperature['80'].modifier.balance = 'ten';
    }
  });
  const assertOutputsPreserved = seedOutputSentinels(options.outputDirectory);

  assert.throws(
    () => exportDay1(options),
    { message: 'Invalid tea source: temperature[80].modifier.balance must be a finite number' }
  );
  assertOutputsPreserved();
});
