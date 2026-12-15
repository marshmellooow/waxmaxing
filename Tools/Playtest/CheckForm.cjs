// Local contract test. No network, Google account, trigger, or actual form is used.
'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const online = process.argv.includes('--online');
const round = online ? 'PT02' : 'PT01';
const file = online ? 'Google-Formular-PT02.txt' : 'Google-Formular.txt';
const source = fs.readFileSync(path.resolve(__dirname, '../../output/Playtest', file), 'utf8');
const itemMethods = ['Title', 'HelpText', 'Required', 'Choices', 'ChoiceValues', 'Rows', 'Columns'];
const formMethods = ['Description', 'CollectEmail', 'LimitOneResponsePerUser', 'PublishingSummary',
  'ShowLinkToRespondAgain', 'AllowResponseEdits', 'ShuffleQuestions', 'ProgressBar', 'ConfirmationMessage'];
function withSetters(out, names) {
  for (const name of names) out['set' + name] = (value) => {out[name] = value; return out;};
  return out;
}

function check(advanced) {
  const values = new Map(), logs = [], sections = [[]];
  let creates = 0, opens = 0, pages = 0;
  let board;
  const FormApp = {
    PageNavigationType: {SUBMIT: 'submit'},
    create(title, published) {
      creates++;
      assert.ok(title.includes(round));
      assert.equal(published, false);
      board = withSetters({
        getEditUrl: () => 'mock://form/draft/edit',
        getId: () => round+'-test-id',
        supportsAdvancedResponderPermissions: () => advanced,
        isPublished() {assert.ok(advanced);return false;}
      }, formMethods);
      for (const type of ['MultipleChoice','PageBreak','Grid','Text','ParagraphText']) {
        board['add' + type + 'Item'] = () => {
          if (type === 'PageBreak') sections.push([]), pages++;
          const item = withSetters({type, page: pages}, itemMethods);
          if (type === 'MultipleChoice') item.createChoice = (text,target) => ({text,target});
          sections[pages].push(item);
          return item;
        };
      }
      return board;
    },
    openById(id) {assert.equal(id,round+'-test-id'); opens++; return board;}
  };
  const ctx = vm.createContext({
    FormApp, PropertiesService: {getUserProperties() {return {
      getProperty: key => values.get(key),
      setProperty: (key,v) => values.set(key,v)
    };}}, console: {log: m => logs.push(m)}
  });
  const run = text => vm.runInContext(text,ctx,{timeout:2000});
  run(source);
  run('erstellePlaytest()');
  run('erstellePlaytest()');
  assert.equal(creates,1);
  assert.equal(opens,1);
  assert.equal(values.size,1);
  assert.equal(values.get('waxmaxing_'+round.toLowerCase()+'_form_id'),round+'-test-id');
  assert.ok(logs[0].includes('/edit'));
  assert.ok(logs.at(-1).includes('/edit'));
  assert.equal(sections.length,3);
  assert.deepEqual(sections.map(s=>s.length),online ? [1,15,7] : [1,12,7]);
  const questions = sections.flat().filter(q=>q.type!=='PageBreak');
  assert.ok(questions.every(q=>q.Title));
  assert.equal(questions.length,online ? 21 : 18);
  const pageItems=questions.flatMap(q=>q.type==='Grid'?Array.from(q.Rows):[q.Title]);
  assert.equal(new Set(pageItems).size,online ? 29 : 26);
  if (online) {
    for (const word of ['Verbindung', 'Personen', 'Wachsschnitte']) {
      assert.ok(sections[1].some(q=>q.Title.includes(word) && !q.Required));
    }
  }
  assert.deepEqual(questions.filter(q=>q.type==='Grid').map(q=>[q.Rows.length,q.Columns.length]),[[3,4],[7,6]]);
  const start = sections[0][0], issue = sections[1].at(-1);
  assert.deepEqual(questions.filter(q=>q.Required),[start,issue]);
  assert.equal(start.Choices.length,3);
  assert.equal(issue.Choices.length,2);
  assert.equal(start.Choices[0].target, sections[1][0]);
  assert.equal(start.Choices[1].target, sections[2][0]);
  assert.equal(start.Choices[2].target, sections[2][0]);
  assert.equal(issue.Choices[0].text,'Nein');
  assert.equal(issue.Choices[0].target,'submit');
  assert.equal(issue.Choices[1].text,'Ja');
  assert.equal(issue.Choices[1].target,sections[2][0]);
  assert.ok(sections[2].every(q=>!q.Required));
  for (const flag of ['CollectEmail','LimitOneResponsePerUser','PublishingSummary','ShowLinkToRespondAgain',
                      'AllowResponseEdits','ShuffleQuestions']) assert.equal(board[flag],false);
  assert.ok(board.ProgressBar && board.ConfirmationMessage.includes(round));
}
check(true);
check(false);
console.log('PASS '+round+' · '+(online ? 29 : 26)+' prompts · 4 response paths · private draft · repeat run · local mock only');
