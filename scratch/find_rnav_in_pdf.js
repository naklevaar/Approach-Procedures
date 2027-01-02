const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Find where "RNAV" appears
let idx = 0;
while ((idx = raw.indexOf('RNAV', idx)) !== -1) {
    console.log('Found RNAV at', idx);
    const snippet = raw.substring(Math.max(0, idx - 100), Math.min(raw.length, idx + 1000));
    console.log(snippet.replace(/\n\s*\n/g, '\n'));
    idx += 4;
}
