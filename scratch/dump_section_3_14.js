const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');
const lines = raw.split('\n');

// Print lines 12600 to 13900 where readable text or hex appears
let out = [];
for (let i = 12600; i < 13900; i++) {
    const l = lines[i];
    if (l.includes('TJ') || l.includes('Tj') || l.includes('[((') || l.includes('[<')) {
        out.push(`L${i}: ${l}`);
    }
}
fs.writeFileSync('scratch/section_3_14_raw.txt', out.join('\n'));
console.log('Saved', out.length, 'lines to scratch/section_3_14_raw.txt');
