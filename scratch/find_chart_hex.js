const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Find all matches of hex 0026 004B 0044 0055 0057 or "Chart"
let idx = 0;
while ((idx = raw.indexOf('0026004B', idx)) !== -1) {
    console.log('Found 0026004B at', idx);
    console.log(raw.substring(Math.max(0, idx - 500), Math.min(raw.length, idx + 1500)));
    idx += 8;
}
