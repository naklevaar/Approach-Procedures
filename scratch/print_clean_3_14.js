const fs = require('fs');

const raw = fs.readFileSync('scratch/section_3_14_full.txt', 'utf-8');
const lines = raw.split('\n');

for (let line of lines) {
    let trimmed = line.trim();
    if (!trimmed) continue;
    // skip raw pdf graphics commands like re, W*, rg, RG, etc.
    if (/^[\d\.\s\/\*qQrgRGeEMCBDCWnf]+$/.test(trimmed)) continue;
    if (trimmed.startsWith('/MCID') || trimmed.startsWith('EMC') || trimmed.startsWith('/P')) continue;
    console.log(trimmed);
}
