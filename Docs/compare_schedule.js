// compare_schedule.js — CommonJS + node-fetch v2
// Usage: node compare_schedule.js
// Requires: npm install node-fetch@2

const fetch = require('node-fetch');
const fs = require('fs');
const path = require('path');

const BASE_URL = 'http://localhost:5243';
const TOKEN = process.env.JWT_TOKEN || '';

// All section IDs 1-52
const SECTION_IDS = Array.from({ length: 52 }, (_, i) => i + 1);

// Day mapping
const DAY_MAP = {
  'Mon': 1, 'Thứ 2': 1,
  'Tue': 2, 'Thứ 3': 2,
  'Wed': 3, 'Thứ 4': 3,
  'Thu': 4, 'Thứ 5': 4,
  'Fri': 5, 'Thứ 6': 5,
  'Sat': 6, 'Thứ 7': 6,
};

function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }

async function apiFetch(urlPath, options = {}) {
  const res = await fetch(`${BASE_URL}${urlPath}`, {
    headers: {
      'Content-Type': 'application/json',
      ...(TOKEN ? { Authorization: `Bearer ${TOKEN}` } : {})
    },
    ...options
  });
  const json = await res.json();
  if (!json.success) throw new Error(`API Error on ${urlPath}: ${json.message || JSON.stringify(json)}`);
  return json.data;
}

// ─── Step 1: Solve ───────────────────────────────────────
async function solve() {
  console.log('⏳ Calling /api/schedule/solve with 52 sections...');
  const data = await apiFetch('/api/schedule/solve', {
    method: 'POST',
    body: JSON.stringify({ name: 'Benchmark Test', courseSectionIds: SECTION_IDS })
  });
  console.log(`   Job enqueued: ${data.jobId}`);
  return data.jobId;
}

// ─── Step 2: Poll until done ──────────────────────────────
async function waitForResult(jobId) {
  console.log(`⏳ Polling job ${jobId}...`);
  for (let i = 0; i < 90; i++) {
    await sleep(2000);
    const data = await apiFetch(`/api/schedule/solve/${jobId}`);
    const pct = data.progress ? data.progress.percentage : 0;
    process.stdout.write(`\r   Status: ${data.status} ${pct}%   `);
    if (data.status === 'Completed') {
      console.log('\n✅ Solved!');
      return data.result;
    }
    if (data.status === 'Failed') {
      throw new Error(`Solve failed: ${data.error}`);
    }
  }
  throw new Error('Timeout waiting for solve result');
}

// ─── Step 3: Parse CSV ────────────────────────────────────
function normalizeName(s) {
  if (!s) return '';
  return s.toLowerCase()
    .replace(/_?hp\d+/gi, '')
    .replace(/\(.*?\)/g, '')
    .replace(/online/gi, '')
    .replace(/\s+/g, ' ')
    .trim();
}

function parseCsv(csvText) {
  const entries = [];
  // Split by newlines (handle both CRLF and LF)
  const raw = csvText.replace(/\r\n/g, '\n').replace(/\r/g, '\n');
  
  // Parse multi-line CSV cells by tracking quoted strings
  const lines = [];
  let currentLine = '';
  let inQuote = false;
  for (const ch of raw) {
    if (ch === '"') { inQuote = !inQuote; currentLine += ch; }
    else if (ch === '\n' && !inQuote) { lines.push(currentLine); currentLine = ''; }
    else { currentLine += ch; }
  }
  if (currentLine) lines.push(currentLine);

  let currentDay = null;

  for (const line of lines) {
    // Split CSV columns (simplified: split on comma outside quotes)
    const cols = [];
    let col = '';
    let q = false;
    for (const ch of line) {
      if (ch === '"') { q = !q; }
      else if (ch === ',' && !q) { cols.push(col); col = ''; }
      else { col += ch; }
    }
    cols.push(col);

    // Detect day
    const dayCell = (cols[0] || '').trim().replace(/"/g, '');
    if (dayCell) {
      for (const [key, val] of Object.entries(DAY_MAP)) {
        if (dayCell.includes(key)) { currentDay = val; break; }
      }
    }

    // Detect slot number
    const slotCell = (cols[1] || '').trim().replace(/"/g, '');
    if (!slotCell || slotCell === '-' || isNaN(parseInt(slotCell))) continue;
    const slot = parseInt(slotCell);
    if (!currentDay) continue;

    // Scan content columns (from index 3 onward)
    for (let c = 3; c < cols.length; c++) {
      const cell = (cols[c] || '').trim().replace(/"/g, '');
      if (!cell) continue;

      // Cell format: "Course Name\nTeacher Name\nRoom" or similar
      const parts = cell.split('\n').map(s => s.trim()).filter(Boolean);
      if (parts.length === 0) continue;

      const courseName = normalizeName(parts[0]);
      if (!courseName) continue;

      entries.push({ courseName, day: currentDay, slot });
    }
  }

  return entries;
}

// ─── Step 4: Parse API result ─────────────────────────────
function parseApiResult(scheduleDto) {
  const { lessons, timeSlots, courses, subjects, courseSections } = scheduleDto;
  const entries = [];

  const slotById = {};
  (timeSlots || []).forEach(ts => slotById[ts.id] = ts);
  const courseById = {};
  (courses || []).forEach(c => courseById[c.id] = c);
  const sectionById = {};
  (courseSections || []).forEach(s => sectionById[s.id] = s);
  const subjectById = {};
  (subjects || []).forEach(s => subjectById[s.id] = s);

  for (const lesson of (lessons || [])) {
    if (!lesson.timeSlotId) continue;
    const ts = slotById[lesson.timeSlotId];
    if (!ts) continue;

    const section = sectionById[lesson.courseSectionId];
    const course = section ? courseById[section.courseId] : null;
    const subject = subjectById[lesson.subjectId];
    const rawName = (course && course.name) || (subject && subject.name) || '';
    const courseName = normalizeName(rawName);
    if (!courseName) continue;

    // Map DayOfWeek enum (Sunday=0 in .NET, but we use Mon=1..Sat=6)
    const dayNum = typeof ts.dayOfWeek === 'number' ? ts.dayOfWeek : 
                   ['Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday']
                     .indexOf(ts.dayOfWeek);

    // Convert to Monday=1 ... Saturday=6 (skip Sunday=0)
    const day = dayNum === 0 ? 7 : dayNum;

    // Get slot from start time
    const startHour = ts.startTime ? parseInt(ts.startTime.split(':')[0]) : 0;
    const slotMap = {7:1, 8:2, 9:3, 10:4, 11:5, 13:6, 14:7, 15:8, 16:9, 17:10};
    const slot = slotMap[startHour] || 0;

    entries.push({ courseName, day, slot });
  }

  return entries;
}

// ─── Step 5: Compare ──────────────────────────────────────
function compare(csvEntries, apiEntries) {
  const toKey = e => `${e.courseName}|${e.day}|${e.slot}`;
  const csvSet = new Set(csvEntries.map(toKey));
  const apiSet = new Set(apiEntries.map(toKey));

  const matched = [...apiSet].filter(x => csvSet.has(x)).length;
  const unionSize = new Set([...csvSet, ...apiSet]).size;
  
  const jaccard   = unionSize > 0 ? matched / unionSize : 0;
  const precision = apiSet.size > 0 ? matched / apiSet.size : 0;
  const recall    = csvSet.size > 0 ? matched / csvSet.size : 0;
  const f1        = (precision + recall) > 0 ? 2 * precision * recall / (precision + recall) : 0;

  return { jaccard, precision, recall, f1, csvTotal: csvSet.size, apiTotal: apiSet.size, matched };
}

// ─── Main ─────────────────────────────────────────────────
async function main() {
  // Read CSV files
  const docsDir = path.join(__dirname);
  const csvFiles = {
    '2022': fs.readFileSync(path.join(docsDir, 'sheduleData2022.csv'), 'utf-8'),
    '2023': fs.readFileSync(path.join(docsDir, 'sheduleData2023.csv'), 'utf-8'),
    '2024': fs.readFileSync(path.join(docsDir, 'sheduleData2024.csv'), 'utf-8'),
  };

  const csvParsed = {};
  for (const [year, text] of Object.entries(csvFiles)) {
    csvParsed[year] = parseCsv(text);
    console.log(`📄 CSV ${year}: ${csvParsed[year].length} lesson-slot entries`);
  }

  // Solve
  const jobId = await solve();
  const result = await waitForResult(jobId);

  if (!result || !result.schedule) {
    throw new Error('No schedule data in result');
  }

  const apiEntries = parseApiResult(result.schedule);
  console.log(`\n🤖 API Result: ${apiEntries.length} placed lessons\n`);

  // Print some examples
  console.log('Sample API entries:');
  apiEntries.slice(0, 5).forEach(e => console.log(`  Day${e.day} Slot${e.slot}: ${e.courseName}`));

  // Compare
  console.log('\n' + '═'.repeat(60));
  console.log('📊  SCHEDULE SIMILARITY REPORT');
  console.log('═'.repeat(60));

  let bestF1 = 0, bestYear = '';
  for (const [year, csvEntries] of Object.entries(csvParsed)) {
    const s = compare(csvEntries, apiEntries);
    if (s.f1 > bestF1) { bestF1 = s.f1; bestYear = year; }
    
    console.log(`\n📅  vs ${year} CSV:`);
    console.log(`   CSV unique (course+day+slot): ${s.csvTotal}`);
    console.log(`   API unique (course+day+slot): ${s.apiTotal}`);
    console.log(`   Matched:    ${s.matched}`);
    console.log(`   Precision:  ${(s.precision * 100).toFixed(1)}%`);
    console.log(`   Recall:     ${(s.recall * 100).toFixed(1)}%`);
    console.log(`   F1 Score:   ${(s.f1 * 100).toFixed(1)}%  ← Overall Similarity`);
    console.log(`   Jaccard:    ${(s.jaccard * 100).toFixed(1)}%`);
  }

  console.log('\n' + '═'.repeat(60));
  console.log(`🏆  Best match: ${bestYear} (F1 = ${(bestF1 * 100).toFixed(1)}%)`);
  console.log('═'.repeat(60));
  console.log('\nNote: Similarity = same course placed on same (day, session).');
  console.log('Teacher & room assignment is NOT compared here.');
}

main().catch(err => {
  console.error('❌ Error:', err.message);
  process.exit(1);
});
