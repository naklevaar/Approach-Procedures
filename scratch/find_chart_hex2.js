const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

let idx = 0;
while ((idx = raw.indexOf('<0026>', idx)) !== -1) {
    console.log('Found <0026> at', idx);
    console.log(raw.substring(Math.max(0, idx - 500), Math.min(raw.length, idx + 1500)));
    idx += 6;
}
