'use strict';

const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

function invalid(source, message) {
  throw new Error(`Invalid ${source} source: ${message}`);
}

function isRecord(value) {
  return value !== null && typeof value === 'object' && !Array.isArray(value);
}

function requireRecord(value, label, source) {
  if (!isRecord(value)) invalid(source, `${label} must be an object`);
  return value;
}

function requireArray(value, label, source) {
  if (!Array.isArray(value)) invalid(source, `${label} must be an array`);
  return value;
}

function requireExactCount(values, expectedCount, label, source) {
  if (values.length !== expectedCount) {
    invalid(
      source,
      `${label} must contain exactly ${expectedCount} entries (received ${values.length})`
    );
  }
  return values;
}

function requireString(value, label, source) {
  if (typeof value !== 'string' || value.length === 0) {
    invalid(source, `${label} must be a non-empty string`);
  }
  return value;
}

function requireFiniteNumber(value, label, source) {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    invalid(source, `${label} must be a finite number`);
  }
  return value;
}

function requireInteger(value, label, source) {
  requireFiniteNumber(value, label, source);
  if (!Number.isInteger(value)) invalid(source, `${label} must be an integer`);
  return value;
}

function validateStringArray(value, label, source) {
  const values = requireArray(value, label, source);
  values.forEach((item, index) => requireString(item, `${label}[${index}]`, source));
  return values;
}

function validateNumericArray(value, label, source) {
  const values = requireArray(value, label, source);
  values.forEach((item, index) => requireFiniteNumber(item, `${label}[${index}]`, source));
  return values;
}

function validateNumericMap(value, label, source) {
  const attributes = requireRecord(value, label, source);
  for (const [id, attributeValue] of Object.entries(attributes)) {
    requireFiniteNumber(attributeValue, `${label}.${id}`, source);
  }
  return attributes;
}

function validateDialogueLines(value, label) {
  const lines = requireArray(value, label, 'story');
  lines.forEach((line, index) => {
    const itemLabel = `${label}[${index}]`;
    requireRecord(line, itemLabel, 'story');
    requireString(line.speaker, `${itemLabel}.speaker`, 'story');
    requireString(line.text, `${itemLabel}.text`, 'story');
  });
  return lines;
}

function normalizeStringArray(value, label) {
  if (value === undefined || value === null) return [];
  return validateStringArray(value, label, 'story');
}

function normalizeThresholds(value, label) {
  if (value === undefined || value === null) return [];
  const attributes = validateNumericMap(value, label, 'story');
  return Object.entries(attributes).map(([id, attributeValue]) => ({
    id,
    value: attributeValue
  }));
}

function normalizeOptionalNumber(value, label) {
  if (value === undefined || value === null) return -1;
  return requireFiniteNumber(value, label, 'story');
}

function normalizeRule(rule, label) {
  requireRecord(rule, label, 'story');
  return {
    bases: normalizeStringArray(rule.bases, `${label}.bases`),
    addons: normalizeStringArray(rule.addons, `${label}.addons`),
    minTemperature: normalizeOptionalNumber(rule.minTemperature, `${label}.minTemperature`),
    minSteep: normalizeOptionalNumber(rule.minSteep, `${label}.minSteep`),
    minAttributes: normalizeThresholds(rule.minAttributes, `${label}.minAttributes`),
    maxAttributes: normalizeThresholds(rule.maxAttributes, `${label}.maxAttributes`)
  };
}

function normalizeRuleArray(value, label) {
  if (value === undefined || value === null) return [];
  return requireArray(value, label, 'story').map((rule, index) => (
    normalizeRule(rule, `${label}[${index}]`)
  ));
}

function validateFeedback(feedback, label) {
  requireRecord(feedback, label, 'story');
  requireString(feedback.title, `${label}.title`, 'story');
  requireString(feedback.text, `${label}.text`, 'story');
  requireString(feedback.quote, `${label}.quote`, 'story');
  requireFiniteNumber(feedback.memoryGain, `${label}.memoryGain`, 'story');
  requireFiniteNumber(feedback.understandingGain, `${label}.understandingGain`, 'story');
  validateStringArray(feedback.facts, `${label}.facts`, 'story');
  if (feedback.flags !== undefined) validateFlags(feedback.flags, `${label}.flags`);
}

function normalizeTeaProfile(value, dayNumber) {
  const label = `Day ${dayNumber} teaProfile`;
  const profile = requireRecord(value, label, 'story');
  requireString(profile.preferredRecipe, `${label}.preferredRecipe`, 'story');

  const ideal = requireRecord(profile.ideal, `${label}.ideal`, 'story');
  requireString(ideal.base, `${label}.ideal.base`, 'story');
  requireString(ideal.addon, `${label}.ideal.addon`, 'story');
  const temperatures = validateNumericArray(
    ideal.temperature,
    `${label}.ideal.temperature`,
    'story'
  );
  const steepValues = validateNumericArray(ideal.steep, `${label}.ideal.steep`, 'story');
  if (temperatures.length !== 2 || temperatures[0] > temperatures[1]) {
    invalid('story', `${label}.ideal.temperature must be an ascending two-value range`);
  }
  if (steepValues.length !== 2 || steepValues[0] > steepValues[1]) {
    invalid('story', `${label}.ideal.steep must be an ascending two-value range`);
  }

  const targetAttributes = validateNumericMap(profile.targetAttributes, `${label}.targetAttributes`, 'story');
  const requiredAttributes = [[], ['warm', 'calm', 'memory', 'bitter'],
    ['warm', 'comfort', 'sweet', 'bitter'], ['memory', 'bitter', 'calm', 'sweet'],
    ['balance', 'warm', 'memory', 'bitter']][dayNumber];
  const knownAttributes = new Set(['focus', 'calm', 'balance', 'warm', 'memory', 'energy', 'sweet', 'comfort', 'bitter']);
  for (const id of requiredAttributes) requireFiniteNumber(targetAttributes[id], `${label}.targetAttributes.${id}`, 'story');
  for (const id of Object.keys(targetAttributes)) {
    if (!knownAttributes.has(id)) invalid('story', `${label}.targetAttributes contains unknown attribute ${id}`);
  }
  requireString(profile.hint, `${label}.hint`, 'story');

  const grading = requireRecord(profile.grading, `${label}.grading`, 'story');
  const gradeFeedback = requireRecord(profile.gradeFeedback, `${label}.gradeFeedback`, 'story');
  for (const grade of ['A', 'B', 'C']) {
    validateFeedback(gradeFeedback[grade], `${label}.gradeFeedback.${grade}`);
  }

  const cRules = requireExactCount(
    normalizeRuleArray(grading.cRules, `${label}.grading.cRules`),
    [0, 4, 2, 3, 3][dayNumber],
    `${label}.grading.cRules`,
    'story'
  );
  const bRules = requireExactCount(
    normalizeRuleArray(grading.bRules, `${label}.grading.bRules`),
    dayNumber === 4 ? 3 : 2,
    `${label}.grading.bRules`,
    'story'
  );

  if (profile.feedbackVariants !== undefined) validateConditionalLines(profile.feedbackVariants, `${label}.feedbackVariants`);
  return {
    ...profile,
    grading: { cRules, bRules }
  };
}

function validateCustomer(customer, label) {
  requireRecord(customer, label, 'story');
  for (const field of ['id', 'name', 'role', 'portrait', 'portraitAlt']) {
    requireString(customer[field], `${label}.${field}`, 'story');
  }
  const initial = requireRecord(customer.initial, `${label}.initial`, 'story');
  for (const field of ['trust', 'stress', 'nostalgia']) {
    requireFiniteNumber(initial[field], `${label}.initial.${field}`, 'story');
  }
  validateStringArray(customer.moods, `${label}.moods`, 'story');
}

function validateArt(art) {
  const label = 'Day 1 art';
  requireRecord(art, label, 'story');
  for (const field of [
    'background',
    'backgroundAlt',
    'evidence',
    'evidenceAlt',
    'journal',
    'journalAlt',
    'transition',
    'transitionAlt'
  ]) {
    requireString(art[field], `${label}.${field}`, 'story');
  }
}

function validateHistoricalAnchor(anchor) {
  const label = 'Day 1 historicalAnchor';
  requireRecord(anchor, label, 'story');
  requireString(anchor.title, `${label}.title`, 'story');
  validateStringArray(anchor.facts, `${label}.facts`, 'story');
  requireString(anchor.boundary, `${label}.boundary`, 'story');
}

function validateObservation(observation) {
  const label = 'Day 1 observation';
  requireRecord(observation, label, 'story');
  for (const field of ['clue', 'text', 'interpretation']) {
    requireString(observation[field], `${label}.${field}`, 'story');
  }
  validateStringArray(observation.facts, `${label}.facts`, 'story');
  requireFiniteNumber(observation.stressDelta, `${label}.stressDelta`, 'story');
  requireFiniteNumber(observation.nostalgiaDelta, `${label}.nostalgiaDelta`, 'story');
}

const knownFlags = new Set(['day1_preservation', 'letter_status', 'tomori_accountability',
  'tomori_consent_focus', 'tomori_resolved', 'sakiko_evidence_stance', 'sakiko_stance']);

function validateFlags(flags, label) {
  requireRecord(flags, label, 'story');
  for (const [name, value] of Object.entries(flags)) {
    if (!knownFlags.has(name)) invalid('story', `${label} contains unknown flag ${name}`);
    if (typeof value !== 'boolean') requireString(value, `${label}.${name}`, 'story');
    if (typeof value === 'string' && !value.trim()) invalid('story', `${label}.${name} must not be blank`);
  }
}

function validateWhen(entry, label) {
  if (entry.whenFlag !== undefined || entry.whenEquals !== undefined) invalid('story', `${label} must use nested when`);
  if (entry.when === undefined) return;
  requireRecord(entry.when, `${label}.when`, 'story');
  if (!knownFlags.has(entry.when.flag)) invalid('story', `${label}.when.flag is unknown`);
  validateFlags({ [entry.when.flag]: entry.when.equals }, `${label}.when`);
}

function validateConditionalLines(lines, label) {
  validateDialogueLines(lines, label);
  if (!lines.length) invalid('story', `${label} must not be empty`);
  lines.forEach((entry, index) => validateWhen(entry, `${label}[${index}]`));
}

function validateConversation(conversation, dayNumber) {
  const label = `Day ${dayNumber} conversation`;
  requireRecord(conversation, label, 'story');
  requireString(conversation.prompt, `${label}.prompt`, 'story');
  requireExactCount(
    validateDialogueLines(conversation.previewLines, `${label}.previewLines`),
    3,
    `${label}.previewLines`,
    'story'
  );
  const choices = requireArray(conversation.choices, `${label}.choices`, 'story');
  requireExactCount(choices, 2, `${label}.choices`, 'story');
  choices.forEach((choice, index) => {
    const choiceLabel = `${label}.choices[${index}]`;
    requireRecord(choice, choiceLabel, 'story');
    for (const field of ['id', 'label', 'response']) {
      requireString(choice[field], `${choiceLabel}.${field}`, 'story');
    }
    requireFiniteNumber(choice.understandingGain, `${choiceLabel}.understandingGain`, 'story');
    validateStringArray(choice.facts, `${choiceLabel}.facts`, 'story');
    validateFlags(choice.flags, `${choiceLabel}.flags`);
  });
  if (conversation.postTeaChoices !== undefined || conversation.postTeaPrompt !== undefined) {
    if (dayNumber !== 4) invalid('story', `${label} post-tea choices are only declared for Day 4`);
    requireString(conversation.postTeaPrompt, `${label}.postTeaPrompt`, 'story');
    const postChoices = requireArray(conversation.postTeaChoices, `${label}.postTeaChoices`, 'story');
    requireExactCount(postChoices, 2, `${label}.postTeaChoices`, 'story');
    const postIds = new Set();
    postChoices.forEach((choice, index) => {
      const item = `${label}.postTeaChoices[${index}]`;
      requireRecord(choice, item, 'story');
      for (const key of ['id', 'label', 'response']) requireString(choice[key], `${item}.${key}`, 'story');
      if (postIds.has(choice.id)) invalid('story', `${item}.id is duplicated`);
      postIds.add(choice.id);
      if (choice.understandingGain === undefined) choice.understandingGain = 0;
      if (choice.facts === undefined) choice.facts = [];
      requireFiniteNumber(choice.understandingGain, `${item}.understandingGain`, 'story');
      validateStringArray(choice.facts, `${item}.facts`, 'story');
      validateFlags(choice.flags, `${item}.flags`);
    });
  }
}

function validateBackroom(backroom) {
  const label = 'Day 1 backroom';
  requireRecord(backroom, label, 'story');
  for (const field of [
    'journalPrompt',
    'recapTitle',
    'recap',
    'clue',
    'unlockedRecipe',
    'recipeNote'
  ]) {
    requireString(backroom[field], `${label}.${field}`, 'story');
  }
}

function createDayBundle(story, dayNumber = 1) {
  requireRecord(story, 'window.NeonTeahouseStory', 'story');
  requireInteger(story.version, 'story.version', 'story');
  requireInteger(story.saveSchemaVersion, 'story.saveSchemaVersion', 'story');
  requireExactCount(
    validateDialogueLines(story.prologue, 'story.prologue'),
    4,
    'story.prologue',
    'story'
  );

  const days = requireRecord(story.days, 'story.days', 'story');
  const day = days[dayNumber];
  if (day === undefined || day === null) invalid('story', `Day ${dayNumber} is missing`);
  requireRecord(day, `Day ${dayNumber}`, 'story');
  const customerId = requireString(day.customerId, `Day ${dayNumber} customerId`, 'story');

  const characters = requireRecord(story.characters, 'story.characters', 'story');
  const customer = characters[customerId];
  if (customer === undefined || customer === null) {
    invalid('story', `customer "${customerId}" is missing`);
  }
  validateCustomer(customer, `customer "${customerId}"`);

  for (const field of ['title', 'subtitle', 'location', 'clock', 'description', 'clue']) {
    requireString(day[field], `Day 1 ${field}`, 'story');
  }
  validateArt(day.art);
  validateHistoricalAnchor(day.historicalAnchor);
  requireExactCount(
    validateDialogueLines(day.introLines, 'Day 1 introLines'),
    5,
    'Day 1 introLines',
    'story'
  );
  validateObservation(day.observation);
  validateConversation(day.conversation, dayNumber);
  const teaProfile = normalizeTeaProfile(day.teaProfile, dayNumber);
  validateDialogueLines(day.departureLines, `Day ${dayNumber} departureLines`);
  validateBackroom(day.backroom);

  const extensions = {};
  // Keep the shipped Day 1 byte layout; no invented beats or new gate in its legacy export.
  if (dayNumber !== 1) {
    for (const key of ['supportingBeatLines', 'postConversationLines']) {
      if (day[key] !== undefined) {
        validateConditionalLines(day[key], key);
        extensions[key] = day[key];
      }
    }
    if (day.departureVariants !== undefined) {
      const variants = requireArray(day.departureVariants, 'departureVariants', 'story');
      if (!variants.length) invalid('story', 'departureVariants must not be empty');
      variants.forEach((entry, index) => {
        requireRecord(entry, `departureVariants[${index}]`, 'story');
        validateWhen(entry, `departureVariants[${index}]`);
        validateDialogueLines(entry.lines, `departureVariants[${index}].lines`);
      });
      extensions.departureVariants = variants;
    }
    if (day.identityRevealLines !== undefined) {
      validateDialogueLines(day.identityRevealLines, 'identityRevealLines');
      extensions.identityRevealLines = day.identityRevealLines;
    }
    if (day.gate !== undefined) {
      requireRecord(day.gate, 'gate', 'story');
      for (const key of ['title', 'description', 'next']) requireString(day.gate[key], `gate.${key}`, 'story');
      extensions.gate = day.gate;
    }
  }

  return {
    schemaVersion: 1,
    storyVersion: story.version,
    saveSchemaVersion: story.saveSchemaVersion,
    prologue: dayNumber === 1 ? story.prologue : [],
    customer,
    title: day.title,
    subtitle: day.subtitle,
    location: day.location,
    clock: day.clock,
    description: day.description,
    art: day.art,
    historicalAnchor: day.historicalAnchor,
    introLines: day.introLines,
    clue: day.clue,
    observation: day.observation,
    conversation: day.conversation,
    teaProfile,
    departureLines: day.departureLines,
    backroom: day.backroom,
    ...extensions
  };
}

function normalizePoints(value, label) {
  const points = requireRecord(value, `tea.${label}`, 'tea');
  const numericValues = new Set();
  const normalized = Object.entries(points).map(([rawValue, point]) => {
    const numericValue = Number(rawValue);
    if (rawValue.trim() === '' || !Number.isFinite(numericValue)) {
      invalid('tea', `${label} point "${rawValue}" must have a numeric key`);
    }
    if (numericValues.has(numericValue)) {
      invalid('tea', `${label} has duplicate numeric point ${numericValue}`);
    }
    numericValues.add(numericValue);

    const pointLabel = `${label}[${rawValue}]`;
    requireRecord(point, pointLabel, 'tea');
    requireString(point.name, `${pointLabel}.name`, 'tea');
    const attributes = validateNumericMap(point.modifier, `${pointLabel}.modifier`, 'tea');
    return { value: numericValue, name: point.name, attributes };
  });
  return normalized.sort((left, right) => left.value - right.value);
}

function validateTeaOption(option, label) {
  requireRecord(option, label, 'tea');
  for (const field of ['id', 'name', 'desc']) {
    requireString(option[field], `${label}.${field}`, 'tea');
  }
  validateStringArray(option.tags, `${label}.tags`, 'tea');
  validateNumericMap(option.attributes, `${label}.attributes`, 'tea');
  for (const field of ['image', 'imageAlt']) {
    if (option[field] !== undefined) requireString(option[field], `${label}.${field}`, 'tea');
  }
}

function validateRecipe(recipe, label) {
  requireRecord(recipe, label, 'tea');
  for (const field of ['id', 'name', 'base', 'addon', 'desc']) {
    requireString(recipe[field], `${label}.${field}`, 'tea');
  }
  validateStringArray(recipe.effects, `${label}.effects`, 'tea');
  for (const field of ['image', 'imageAlt']) {
    if (recipe[field] !== undefined) requireString(recipe[field], `${label}.${field}`, 'tea');
  }
}

function createTeaBundle(teaSource) {
  requireRecord(teaSource, 'tea', 'tea');
  const bases = requireArray(teaSource.bases, 'tea.bases', 'tea');
  const addons = requireArray(teaSource.addons, 'tea.addons', 'tea');
  const recipes = requireArray(teaSource.recipes, 'tea.recipes', 'tea');
  requireExactCount(bases, 4, 'tea.bases', 'tea');
  requireExactCount(addons, 4, 'tea.addons', 'tea');
  bases.forEach((base, index) => validateTeaOption(base, `tea.bases[${index}]`));
  addons.forEach((addon, index) => validateTeaOption(addon, `tea.addons[${index}]`));
  recipes.forEach((recipe, index) => validateRecipe(recipe, `tea.recipes[${index}]`));

  const temperaturePoints = requireExactCount(
    normalizePoints(teaSource.temperature, 'temperature'),
    3,
    'tea.temperaturePoints',
    'tea'
  );
  const steepPoints = requireExactCount(
    normalizePoints(teaSource.steep, 'steep'),
    3,
    'tea.steepPoints',
    'tea'
  );

  return {
    bases,
    addons,
    temperaturePoints,
    steepPoints,
    recipes
  };
}

function readUtf8(filePath, source) {
  try {
    return fs.readFileSync(filePath, 'utf8');
  } catch (error) {
    throw new Error(`Unable to read ${source} source "${filePath}": ${error.message}`, {
      cause: error
    });
  }
}

function loadStory(storyPath) {
  const context = { window: {} };
  vm.createContext(context);
  try {
    vm.runInContext(readUtf8(storyPath, 'story'), context, {
      filename: storyPath,
      timeout: 1000
    });
  } catch (error) {
    if (error.message.startsWith('Unable to read story source')) throw error;
    throw new Error(`Invalid story source: evaluation failed: ${error.message}`, { cause: error });
  }
  return context.window.NeonTeahouseStory;
}

function loadTea(teaPath) {
  const source = readUtf8(teaPath, 'tea');
  try {
    return JSON.parse(source);
  } catch (error) {
    throw new Error(`Invalid tea source: JSON parsing failed: ${error.message}`, { cause: error });
  }
}

function validateOptions(options) {
  if (!isRecord(options)) throw new TypeError('exportDay1 options must be an object');
  const day = options.day === undefined ? 1 : options.day;
  if (!Number.isInteger(day) || day < 1 || day > 4) throw new TypeError('exportDay1 day must be an integer from 1 to 4');
  for (const field of day === 1 ? ['storyPath', 'teaPath', 'outputDirectory'] : ['storyPath', 'outputDirectory']) {
    if (typeof options[field] !== 'string' || options[field].length === 0) {
      throw new TypeError(`exportDay1 ${field} must be a non-empty string`);
    }
  }
}

function exportDay1(options) {
  validateOptions(options);
  const { storyPath, teaPath, outputDirectory, day = 1 } = options;

  // Later-night exports neither read nor write the shared tea or Day 1 files.
  const dayJson = `${JSON.stringify(createDayBundle(loadStory(storyPath), day), null, 2)}\n`;
  const teaJson = day === 1 ? `${JSON.stringify(createTeaBundle(loadTea(teaPath)), null, 2)}\n` : null;

  fs.mkdirSync(outputDirectory, { recursive: true });
  const dayOutputPath = path.join(outputDirectory, `day${day}.json`);
  const teaOutputPath = day === 1 ? path.join(outputDirectory, 'tea.json') : null;
  fs.writeFileSync(dayOutputPath, dayJson, 'utf8');
  if (teaOutputPath) fs.writeFileSync(teaOutputPath, teaJson, 'utf8');
  return { dayOutputPath, teaOutputPath };
}

if (require.main === module) {
  const repoRoot = path.resolve(__dirname, '..', '..');
  const args = process.argv.slice(2);
  if (args.length && !(args.length === 2 && args[0] === '--day')) {
    throw new Error('Usage: node export-day1-content.cjs [--day 1|2|3|4]');
  }
  exportDay1({
    day: args.length ? Number(args[1]) : 1,
    storyPath: path.join(repoRoot, '长安夜话demo', 'data', 'story.js'),
    teaPath: path.join(repoRoot, '长安夜话demo', 'data', 'tea.json'),
    outputDirectory: path.join(repoRoot, 'Assets', 'NeonTeahouse', 'Data')
  });
}

module.exports = { exportDay1 };
