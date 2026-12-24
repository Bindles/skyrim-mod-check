// Builds throw-away Skyrim-shaped folders for testing Skyrim Mod Check.
// Run: node tools/make-fixtures.js
const fs = require('fs');
const path = require('path');
const os = require('os');
const zlib = require('zlib');

const root = path.join(os.tmpdir(), 'smc_fixtures');
fs.rmSync(root, { recursive: true, force: true });
fs.mkdirSync(root, { recursive: true });

const BASE = ['Skyrim.esm', 'Update.esm', 'Dawnguard.esm', 'HearthFires.esm', 'Dragonborn.esm'];

function tes4(masters = [], flags = 0) {
  const subs = [];
  const hedr = Buffer.alloc(12);
  hedr.writeFloatLE(1.7, 0);
  hedr.writeUInt32LE(1, 4);
  hedr.writeUInt32LE(0x800, 8);
  const add = (sig, data) => {
    const h = Buffer.alloc(6);
    h.write(sig, 0, 4, 'ascii');
    h.writeUInt16LE(data.length, 4);
    subs.push(h, data);
  };
  add('HEDR', hedr);
  for (const m of masters) {
    const mb = Buffer.alloc(Buffer.byteLength(m, 'latin1') + 1);
    mb.write(m, 0, 'latin1');
    add('MAST', mb);
    add('DATA', Buffer.alloc(8));
  }
  const body = Buffer.concat(subs);
  const h = Buffer.alloc(24);
  h.write('TES4', 0, 4, 'ascii');
  h.writeUInt32LE(body.length, 4);
  h.writeUInt32LE(flags, 8);
  return Buffer.concat([h, body]);
}

function wstr(s) {
  const b = Buffer.from(s, 'latin1');
  const len = Buffer.alloc(2);
  len.writeUInt16LE(b.length, 0);
  return Buffer.concat([len, b]);
}

function makeSave({ prefix, saveNumber, character, level, location, when, full, light, compression = 0 }) {
  const date = when;
  const ts = date.toISOString().replace(/[-:T]/g, '').slice(0, 14);
  const hexName = Buffer.from(character, 'latin1').toString('hex').toUpperCase();
  const cell = location === 'Ghostshelf Keep - Grand Hall' ? '00EMPKGSKManorInt01' : 'Tamriel';
  const fileName = `${prefix}_A1B2C3D4_1_${hexName}_${cell}_000100_${ts}_${saveNumber}_1.ess`;

  const ft = (BigInt(date.getTime()) + 11644473600000n) * 10000n;
  const head = [];
  head.push(Buffer.from('TESV_SAVEGAME', 'ascii'));
  const tmp = Buffer.alloc(4);
  tmp.writeUInt32LE(4 + 4 + wstr(character).length + 4 + wstr(location).length + wstr('000.01.01').length + wstr('NordRace').length + 2 + 8 + 8 + 4 + 4 + 2, 0);
  head.push(tmp); // header size (not used by the reader)
  const u32 = (n) => { const b = Buffer.alloc(4); b.writeUInt32LE(n >>> 0, 0); return b; };
  head.push(u32(12), u32(saveNumber));
  head.push(wstr(character), u32(level), wstr(location), wstr('000.01.01'), wstr('NordRace'));
  const mid = Buffer.alloc(2 + 4 + 4 + 8 + 4 + 4 + 2);
  mid.writeUInt16LE(1, 0); // sex
  mid.writeFloatLE(25, 2);
  mid.writeFloatLE(100, 6);
  mid.writeBigUInt64LE(ft, 10);
  mid.writeUInt32LE(0, 18); // screenshot width
  mid.writeUInt32LE(0, 22); // screenshot height
  mid.writeUInt16LE(compression, 26);
  head.push(mid);

  const parts = [];
  parts.push(Buffer.from([78])); // form version
  const inner = [];
  inner.push(Buffer.from([full.length]));
  for (const p of full) inner.push(wstr(p));
  const lc = Buffer.alloc(2);
  lc.writeUInt16LE(light.length, 0);
  inner.push(lc);
  for (const p of light) inner.push(wstr(p));
  const pluginInfo = Buffer.concat(inner);
  parts.push(u32(pluginInfo.length), pluginInfo);
  const body = Buffer.concat(parts);

  let tail;
  if (compression === 0) {
    tail = body;
  } else if (compression === 1) {
    const comp = zlib.deflateSync(body);
    tail = Buffer.concat([u32(body.length), u32(comp.length), comp]);
  } else {
    throw new Error('fixture compression not implemented');
  }
  return { fileName, data: Buffer.concat([...head, tail]) };
}

function put(file, data) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, data);
}

function baseFixture(name) {
  const dir = path.join(root, name);
  const game = path.join(dir, 'game');
  const data = path.join(game, 'Data');
  const app = path.join(dir, 'appdata');
  const saves = path.join(dir, 'Saves');
  fs.mkdirSync(data, { recursive: true });
  fs.mkdirSync(app, { recursive: true });
  fs.mkdirSync(saves, { recursive: true });
  for (const b of BASE) put(path.join(data, b), tes4([]));
  return { dir, game, data, app, saves, plugins: path.join(app, 'Plugins.txt'), catalog: path.join(app, 'ContentCatalog.txt') };
}

// ---------- clean fixture (PASS) ----------
{
  const f = baseFixture('pass');
  put(path.join(f.data, 'ExampleMod.esp'), tes4(['Skyrim.esm']));
  put(path.join(f.data, 'ExtraMod.esp'), tes4(['Skyrim.esm', 'Update.esm']));
  put(f.plugins, '# test\n*ExampleMod.esp\n*ExtraMod.esp\n');
  put(f.catalog, JSON.stringify({ ContentCatalog: { Description: 'fixture', Version: '1.1' } }, null, 2));
}

// ---------- rich fixture: order mismatch + missing plugin + likely bad save ----------
{
  const f = baseFixture('rich');
  put(path.join(f.data, 'A.esp'), tes4(['Skyrim.esm']));
  put(path.join(f.data, 'B.esp'), tes4(['Skyrim.esm']));
  put(path.join(f.data, 'L1.esl'), tes4(['Skyrim.esm'], 0x200));
  put(path.join(f.data, 'L2.esl'), tes4(['Skyrim.esm'], 0x200));
  put(f.plugins, '*A.esp\n*B.esp\n*L1.esl\n*L2.esl\n');

  const day1 = new Date(Date.UTC(2026, 11, 20, 17, 0, 0));
  const day2 = new Date(Date.UTC(2026, 11, 21, 17, 0, 0));
  const day3 = new Date(Date.UTC(2026, 11, 22, 17, 0, 0));

  const save1 = makeSave({ prefix: 'Save1', saveNumber: 1, character: 'Tester', level: 5, location: 'Skyrim', when: day1, full: [...BASE, 'B.esp', 'A.esp'], light: ['L1.esl', 'L2.esl'], compression: 0 });
  const save2 = makeSave({ prefix: 'Save2', saveNumber: 2, character: 'Vaelora', level: 12, location: 'Skyrim', when: day2, full: [...BASE, 'A.esp', 'B.esp', 'mff_core.esp'], light: ['L1.esl', 'L2.esl'], compression: 0 });
  const auto1 = makeSave({ prefix: 'Autosave1', saveNumber: 3, character: 'Vaelora', level: 12, location: 'Ghostshelf Keep - Grand Hall', when: day3, full: [...BASE, 'A.esp', 'B.esp'], light: ['L1.esl', 'L2.esl'], compression: 1 });
  put(path.join(f.saves, save1.fileName), save1.data);
  put(path.join(f.saves, save2.fileName), save2.data);
  put(path.join(f.saves, auto1.fileName), auto1.data);
  // Make the mod file change one hour before the autosave.
  const modTime = new Date(day3.getTime() - 60 * 60 * 1000);
  fs.utimesSync(path.join(f.data, 'A.esp'), modTime, modTime);
  put(f.catalog, JSON.stringify({
    ContentCatalog: { Description: 'fixture', Version: '1.1' },
    'CSV2_test_ghostshelf': {
      AchievementSafe: false,
      Files: ['A.esp'],
      FilesSize: 100,
      Timestamp: 1798000000,
      Title: 'Ghostshelf Keep (Family Player Home)',
      Version: '1.0'
    }
  }, null, 2));
}

// ---------- broken masters fixture ----------
{
  const f = baseFixture('masters');
  put(path.join(f.data, 'NeedsMissing.esp'), tes4(['Skyrim.esm', 'MissingMaster.esm']));
  put(path.join(f.data, 'NeedsOff.esp'), tes4(['Skyrim.esm', 'OffMaster.esm']));
  put(path.join(f.data, 'OffMaster.esm'), tes4(['Skyrim.esm'], 1));
  put(path.join(f.data, 'Parent.esp'), tes4(['Skyrim.esm']));
  put(path.join(f.data, 'ChildAfter.esp'), tes4(['Skyrim.esm', 'Parent.esp']));
  put(f.plugins, '*NeedsMissing.esp\n*NeedsOff.esp\n*ChildAfter.esp\n*Parent.esp\n');
  put(f.catalog, JSON.stringify({ ContentCatalog: { Description: 'fixture', Version: '1.1' } }, null, 2));
}

console.log(root);
