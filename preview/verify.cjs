// Run all preview checks from their own directory. Only local HTML is opened.
const fs = require('node:fs');
const path = require('node:path');
const {spawnSync} = require('node:child_process');
const src = path.join(__dirname, 'src');
fs.mkdirSync(path.join(__dirname, 'test-results'),{recursive:true});
const tests = fs.readdirSync(src).filter(f=>/^test(-\w+)?\.cjs$/.test(f));
tests.push(path.join('..','atelier','test-movement.cjs'));
let errors = [];
for (const name of tests) {
  console.log('\n== '+name+' ==');
  const task=spawnSync(process.execPath,[name],{cwd:src,stdio:'inherit'});
  if (task.error || task.status!==0) errors.push(name);
}
if (errors.length) throw new Error('Failed: '+errors.join(', '));
console.log('\nAll '+tests.length+' preview checks passed.');
