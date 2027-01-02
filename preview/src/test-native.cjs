// Compare the offline reference with hit boxes emitted by the C# guide itself.
// Run ./tools/verify.ps1 first. No game connection or live clicks are involved.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const { chromium } = require('playwright-core');

const trace = process.argv[2] || path.resolve(__dirname, '../../artifacts/native/pages.json');
const native = JSON.parse(fs.readFileSync(trace, 'utf8'));
const typography = JSON.parse(fs.readFileSync(path.join(path.dirname(trace), 'type.json'), 'utf8'));
const source = pathToFileURL(path.resolve(__dirname, '../金碟夜航-像素导览.html')).href + '#evening';
const screens = [[1170,748,1], [1296,804,1.75], [940,776,1], [770,790,1], [440,790,1]];
const arcade = ['OutOnALimb','FinerMiner','CuffACur','CrystalTowerStriker','MonsterToss','MooglesPaw'];
const gates = ['AirForceOne','SliceIsRight','AnyWayTheWindBlows','LeapOfFaith','Cliffhanger'];
const anchors = {
  Home: { 'area:race': 'Zonerace', 'area:arcade': 'Zonearcade', 'area:gate': 'Zonegate', 'go:ChocoboRacing': 'PlaceChocoboRacing', 'go:ChocoboBreeding': 'PlaceChocoboBreeding', 'tour': 'Tour' },
  Timeline: { 'page:3': 'PlanLink', 'moreEvents': 'Later' },
  GateRunner: { 'dialog:schedule': 'TourSchedule', 'fold:extras': 'ExtraTour', 'start:gate': 'LaunchTour', 'dialog:fill': 'AddFiller' },
  ChocoboRacing: { 'track': 'Track', 'dialog:prefs': 'RaceSettings', 'dialog:goal': 'RaceGoal', 'start:race': 'StartRaces' },
  ChocoboBreeding: { 'mode': 'Mode', 'fold:training': 'TrainingPrefs', 'start:raise': 'Raise' },
  Mahjong: { 'mahjong': 'Table', 'mahjongStop': 'StopMode', 'dec:rounds': 'LessAmount', 'inc:rounds': 'MoreAmount', 'fold:rating': 'Rating' },
  KeyboundBrawler: { 'dec:rounds': 'LessTypingRounds', 'inc:rounds': 'MoreTypingRounds', 'fold:typing': 'Typing' },
  MiniCactpot: { 'fill:8': 'Slot' },
  JumboCactpot: { 'lottoMode': 'PickMode', 'dec:tickets': 'LessTickets', 'inc:tickets': 'MoreTickets', 'roll': 'Roll' },
  TripleTriad: { 'triad': 'PlayStyle', 'deck': 'Deck', 'triadStop': 'CardGoal', 'fold:cardExtras': 'CardExtras' },
  Deck: { 'deck': 'Deck', 'fold:optimize': 'Optimize' },
  CardTour: { 'triad': 'PlayStyle', 'dec:matchLimit': 'LessTourLimit' },
  OpenTournament: { 'triad': 'PlayStyle' },
  BattlehallCup: { 'triad': 'PlayStyle' },
  Stats: { 'logScope': 'Scope', 'resetScope': 'ResetStats', 'logTab': 'MoneyTab' },
  Settings: { 'wide:0': 'Layout0', 'wide:1': 'Layout1', 'skin:0': 'Palette0', 'skin:1': 'Palette1', 'skin:2': 'Palette2', 'dialog:reset': 'ResetGuide', 'page:14': 'OpenAbout' },
  About: { 'dialog:help': 'Help' },
};

function targets(key) {
  const pairs = { ...anchors[key] };
  if (key === 'ChocoboBreeding' || key === 'ChocoboRacing') pairs['dialog:stats'] = 'BirdDetails';
  if (key === 'Timeline') for (let i = 0; i < 6; i++) pairs['event:' + i] = 'ShowEvent' + i;
  if (arcade.includes(key)) {
    arcade.forEach((game, i) => pairs['mini:' + i] = 'Near' + game);
    pairs['fold:machine'] = 'MachineOptions';
  }
  if (gates.includes(key)) gates.forEach((game, i) => pairs['solo:' + i] = 'Near' + game);
  if ([...arcade, ...gates, 'Mahjong','KeyboundBrawler','MiniCactpot','JumboCactpot','TripleTriad'].includes(key)) {
    pairs['onsite:' + key] = 'Arrival' + key + (arcade.slice(0, 3).includes(key) ? 'Module' : '');
  }
  if (pairs['onsite:' + key] || ['CardTour','OpenTournament','BattlehallCup'].includes(key)) {
    const action = key === 'LeapOfFaith' ? 'leap' : key === 'Cliffhanger' ? 'rescue' : 'mini';
    pairs['start:' + action] = 'Run';
  }
  return pairs;
}

const dialogs = [
  ['ChocoboRacing', 'prefs', 'DismissPrefs'],
  ...['path','skills','raceItems','more'].map(fold => ['ChocoboRacing','prefs','DismissPrefs',fold]),
  ['ChocoboRacing', 'goal', 'DismissGoal'],
  ['ChocoboRacing', 'stats', 'DismissAttributes'],
  ['ChocoboBreeding', 'color', 'DismissColours'],
  ['ChocoboBreeding', 'forms', 'DismissForms'],
  ['ChocoboBreeding', 'firstName', 'DismissRegisterName'],
  ['ChocoboBreeding', 'secondName', 'DismissRegisterName'],
  ['GateRunner', 'schedule', 'DismissProgram'],
  ['GateRunner', 'fill', 'DismissAdd'],
  ['About', 'help', 'DismissGuideHelp'],
  ['Home', 'library', 'FoldMenu'],
  ['Home', 'log', 'DismissSnapshot'],
];

const expanded = [
  ['GateRunner', 'extras', { 'retainer': 'TourBell', 'tourney': 'JoinOpen', 'spares': 'SellSpare', 'vip': 'TourVip' }],
  ['OutOnALimb', 'machine', { 'machine.mgpLimit': 'BalanceStop', 'machine.takeBreak': 'Breaks', 'machine.bell': 'Bell', 'machine.bank': 'CashOut', 'machine.step': 'EditStep', 'machine.minSeconds': 'EditBankAfter', 'defaultStep': 'DefaultStep' }],
  ['FinerMiner', 'machine', { 'machine.mgpLimit': 'BalanceStop', 'machine.takeBreak': 'Breaks', 'machine.bell': 'Bell', 'machine.bank': 'CashOut', 'machine.step': 'EditStep', 'machine.maxRounds': 'EditBankAfter', 'defaultStep': 'DefaultStep' }],
  ['CrystalTowerStriker', 'machine', { 'machine.mgpLimit': 'BalanceStop', 'machine.takeBreak': 'Breaks', 'machine.bell': 'Bell' }],
  ['KeyboundBrawler', 'typing', { 'inc:minDelay': 'MoreTypingFast', 'inc:maxDelay': 'MoreTypingSlow', 'openKeyboard': 'OpenOnStart', 'fixedKeyboard': 'TypingLimited', 'stopAtCap': 'Cap' }],
  ['TripleTriad', 'cardExtras', { 'registerWon': 'Register', 'spares': 'SpareCards', 'cardSearch': 'SearchCards', 'notifyCards': 'NotifyCards', 'playCardSound': 'PlayCardSound', 'autoPlayPanel': 'OpenPlay', 'afterLogout': 'SignOut', 'triadBalance': 'BalanceStop' }],
  ['Mahjong', 'rating', { 'resetLow': 'ResetRating' }],
  ['Timeline', 'tournamentTimes', { 'go:OpenTournament': 'NextOpen', 'go:BattlehallCup': 'NextCup' }],
  ['Deck', 'optimize', { 'deckWorkers': 'EditWorkers', 'deckTimeout': 'EditTimeout', 'showDeckChat': 'DeckChat', 'skipCleared': 'SkipRivals', 'pauseForQuest': 'PauseQuests' }],
  ['ChocoboBreeding', 'training', { 'targetStat:0': 'TrainStat0', 'targetStat:2': 'TrainStat2', 'targetStat:4': 'TrainStat4', 'start:raise': 'Raise', 'targetStat:1': 'TrainStat1', 'targetStat:3': 'TrainStat3' }],
  ['ChocoboBreeding', 'costs', { hereditary: 'Hereditary', learned: 'Learned', 'inc:covers': 'MoreCovers', 'buy': 'BuyForms', 'dec:covers': 'LessCovers' }],
];

async function measure(browser, [w, h, scale]) {
  const page = await browser.newPage({ viewport: { width: w + 90, height: h + 90 }, deviceScaleFactor: scale, offline: true });
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  await page.goto(source);
  const keys = await page.evaluate(async ({w, h}) => {
    await document.fonts.ready;
    // The viewport has 45px of space on every side. applyFrame positions the
    // *inner* guide; its 10px outer frame and viewport-centred modals must
    // share the same origin. Measure everything relative to that outer frame.
    applyFrame({left: 55, top: 55, width: w - 20, height: h - 20});
    s.calm = true;
    go('Home');
    return directory.map(row => row[1]);
  }, {w, h});
  assert.equal(new Set(keys).size, 28, 'Update the destination list in both test suites');
  let checks = 0, typeChecks = 0;
  const compare = (state, boxes, pairs) => {
    const controls = native[state];
    assert.ok(controls, 'Missing native page ' + state);
    assert.ok(pairs.length, 'Missing checks for ' + state);
    for (const [id, name] of pairs) {
      const expected = boxes[id], actual = controls[name];
      const where = [state, id, name].join(' / ');
      if (!expected || !actual) errors.push(where + ' missing ' + (expected ? 'native' : 'reference') + ' control');
      else if (actual.some((v, i) => Math.abs(v - expected[i]) > 5))
        errors.push(where + ' expected [' + expected + '], got [' + actual + ']');
      checks++;
    }
  };
  for (const key of keys) {
    const { boxes, labels } = await page.evaluate(async key => {
      s.mode = 0;
      s.colour = 2;
      s.nameFirst = 0;
      go(key);
      await document.fonts.ready;
      await Promise.all([...document.images].map(img => img.decode()));
      await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
      const found = {};
      for (const node of document.querySelectorAll('#main [data-act],#main [data-key],#bar [data-act]')) {
        const id = node.dataset.act || node.dataset.key;
        const rect = node.getBoundingClientRect();
        if (!id || !rect.width || !rect.height || found[id]) continue;
        const box = [rect.x - 45, rect.y - 45, rect.width, rect.height].map(Math.round);
        // Skip identical routes in the breadcrumb above the content.
        if (key === 'Home' || box[1] >= 126 || id.startsWith('mini:')) found[id] = box;
      }
      document.querySelectorAll('#upcoming .event-line .plain').forEach((node, i) => {
        const r = node.getBoundingClientRect();
        found['event:' + i] = [r.x - 45, r.y - 45, r.width, r.height].map(Math.round);
      });
      const labels = [];
      const selectors = '#main :is(h2,.tag,.check,.artCaption b,.artCaption span,.field > span,.skill-stat > span,button,#upcoming b,#upcoming span),#bar button';
      for (const node of document.querySelectorAll(selectors)) {
        const r = node.getBoundingClientRect();
        if (!r.width || !r.height) continue;
        labels.push({ text: node.innerText, x: r.x - 45, y: r.y - 45, w: r.width, h: r.height,
          size: Math.round(parseFloat(getComputedStyle(node).fontSize)) });
      }
      return { boxes: found, labels };
    }, key);
    // Live statuses, rewards and player data can differ. Compare only identical
    // text occupying the same area, and require matches on every destination.
    const clean = value => value.replace(/[\s›‹·]/gu, '');
    const runs = typography[w + '-' + key];
    let pageChecks = 0;
    for (const label of labels) {
      const caption = clean(label.text);
      if (caption.length < 2 || !/\p{Script=Han}/u.test(caption)) continue;
      const run = runs.find(r => clean(r.Text) === caption &&
        r.X >= label.x - 4 && r.X < label.x + label.w + 4 &&
        Math.abs(r.Y + r.Size / 2 - label.y - label.h / 2) <= 12);
      if (!run) continue;
      if (run.Size !== label.size)
        errors.push([w, key, caption, 'expected ' + label.size + 'px, got ' + run.Size + 'px'].join(' / '));
      pageChecks++;
    }
    assert.ok(pageChecks >= 2, w + '-' + key + ' has too few matching labels');
    typeChecks += pageChecks;
    compare(w + '-' + key, boxes, Object.entries(targets(key)));
  }
  // Trace both expanded controls and popups, including the bottom of the timetable.
  const secondary = w === 1170 || !!native[w + '-Home-library'];
  if (secondary) for (const [key, fold, matches] of expanded) {
    const boxes = await page.evaluate(async ({key, fold}) => {
      s.mode = fold === 'costs' ? 1 : 0;
      s.colour = 2;
      go(key);
      s.open = fold;
      draw();
      await document.fonts.ready;
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      if (fold === 'tournamentTimes') document.getElementById('window-content').scrollTop = 10000;
      const found = {};
      for (const el of document.querySelectorAll('#main .folded :is([data-act], [data-key]), #main .actions [data-act], #main select:is([data-key="hereditary"], [data-key="learned"])')) {
        const id = el.dataset.act || el.dataset.key;
        const box = el.closest('.check') || el;
        const r = box.getBoundingClientRect();
        if (r.width && r.height) found[id] = [r.x - 45, r.y - 45, r.width, r.height].map(Math.round);
      }
      return found;
    }, {key, fold});
    compare([w, key, fold].join('-'), boxes, Object.entries(matches));
  }
  let modalChecks = 0;
  if (secondary) for (const [key, id, close, fold] of dialogs) {
    const state = [w, key, fold || id].join('-');
    const expected = await page.evaluate(async ({key, id, fold}) => {
      s.mode = key === 'ChocoboBreeding' ? 1 : 0;
      s.colour = 2;
      s.nameFirst = id === 'secondName' ? 1 : 0;
      go(key);
      modalFor(id);
      if (fold) { s.open = fold; draw(); }
      await document.fonts.ready;
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      const title = document.querySelector('#modal h2');
      const r = document.querySelector('#modal [data-act="dismiss"]').getBoundingClientRect();
      return { title: title.innerText.trim(), size: parseFloat(getComputedStyle(title).fontSize),
        control: [r.x - 45, r.y - 45, r.width, r.height].map(Math.round) };
    }, {key, id, fold});
    const box = native[state]?.[close];
    if (!box || box.some((v, i) => Math.abs(v - expected.control[i]) > 5))
      errors.push(state + ' expected close at [' + expected.control + '], got [' + box + ']');
    if (!typography[state]?.some(r => r.Text === expected.title && r.Size === expected.size && Math.abs(r.Y - expected.control[1]) <= 12))
      errors.push(state + ' missing title ' + expected.title + ' at ' + expected.size + 'px');
    modalChecks++;
  }
  const lessons = await page.evaluate(() => {
    s = initial();
    s.mode = 1;
    s.train = false;
    go('ChocoboBreeding');
    const field = key => document.querySelector('#main [data-key="' + key + '"]');
    const set = (name, value) => {
      const el = field(name);
      el.value = String(value);
      el.dispatchEvent(new Event('change', { bubbles: true }));
    };
    set('hereditary', breedingSkills.indexOf('体力消耗降低III'));
    set('learned', breedingSkills.indexOf('超级冲刺'));
    const lessonLabel = field('allowLessons').closest('label');
    const hereditaryHint = field('hereditary').closest('.field').title;
    const stages = hereditaryHint.includes('G9 后筛选羽色、星级和先天技能') && hereditaryHint.includes('达标后再学习指定后天技能') && !document.querySelector('#main').innerText.includes('G9 后筛选羽色、星级和先天技能');
    const hint = lessonLabel.title.includes('G9 前按需学习经验值提高 III') && lessonLabel.title.includes('G9 后按目标选育');
    const above = lessonLabel.getBoundingClientRect();
    const after = field('train').closest('label').getBoundingClientRect();
    const before = field('learned').getBoundingClientRect();
    const disabled = () => document.querySelector('#main [data-act="start:raise"]').disabled;
    const amount = document.querySelector('#main .breeding-bill');
    const price = amount.getBoundingClientRect();
    const coin = amount.querySelector('img').getBoundingClientRect();
    const quote = amount.querySelector('.bill-amount').textContent.includes('4,050 金碟币') && coin.width === 20 && coin.height === 20 &&
      !document.querySelector('#main').innerText.includes('达标后学习') &&
      price.top >= after.bottom - 1 && amount.querySelector('.bill-title').textContent.startsWith('预计花费');
    const separate = !Array.from(field('learned').options).some(x => x.text.startsWith('体力消耗降低'));
    const guarded = disabled();
    field('allowLessons').click();
    const enabled = !disabled();
    set('learned', breedingSkills.indexOf('模仿'));
    const reset = !field('allowLessons').checked && disabled();
    set('learned', breedingSkills.indexOf('起跑冲刺'));
    const missing = !field('allowLessons') && disabled();
    set('mode', 2);
    return [stages, hint, quote, separate, guarded, enabled, reset, missing, !field('hereditary') && !field('allowLessons'),
      before.bottom <= above.top + 1 && above.bottom <= after.top + 1];
  });
  assert.deepEqual(lessons, Array(10).fill(true), 'Skill approval at ' + w);
  await page.evaluate(() => {
    s = initial(); s.mode = 1; s.train = true;
    s.hereditary = breedingSkills.indexOf('体力消耗降低III');
    s.learned = breedingSkills.indexOf('超级冲刺');
    go('ChocoboBreeding');
    document.querySelector('#main .breeding-bill').scrollIntoView({block:'center'});
  });
  await page.mouse.move(1, 1);
  const bill = page.locator('#main .breeding-bill'), tip = bill.locator('#bill-tip');
  assert.equal(await tip.isVisible(), false);
  const beforeBill = await bill.boundingBox();
  await bill.hover();
  assert.equal(await tip.isVisible(), true);
  assert.match(await tip.innerText(), /退役前传承[\s\S]*达标后学习[\s\S]*达标后训练/);
  await page.mouse.move(1, 1);
  assert.equal(await tip.isVisible(), false);
  assert.deepEqual(await bill.boundingBox(), beforeBill);
  await page.close();
  assert.ok(typeChecks >= 240, 'Insufficient typography coverage at ' + w + ' (' + typeChecks + ')');
  assert.deepEqual(errors, [], 'Guide geometry changed at ' + w + ' ' + errors.join('\n'));
  console.log(w + ' at ' + scale + 'x • ' + keys.length + ' pages • ' + checks + ' rectangles within 5 logical pixels • ' + typeChecks + ' font sizes • ' + modalChecks + ' dialog states');
}

(async () => {
  const browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    headless: true, args: ['--disable-background-networking', '--disable-default-apps', '--disable-sync']
  });
  try {
    for (const screen of screens) await measure(browser, screen);
  } finally {
    await browser.close();
  }
})().catch(err => { console.error(err); process.exitCode = 1; });
