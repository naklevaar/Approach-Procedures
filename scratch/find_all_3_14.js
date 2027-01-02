const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Search for '3.14' with word boundaries or similar
const regex = /3\.14/g;
let m;
while ((m = regex.exec(raw)) !== null) {
    console.log('Match index:', m.index);
    const start = Math.max(0, m.index - 200);
    const end = Math.min(raw.length, m.index + 800);
    console.log(raw.substring(start, end).replace(/\n\s*\n/g, '\n'));
}
