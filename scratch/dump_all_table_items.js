const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');
const lines = raw.split('\n');

const out = [];
for (let i = 11000; i < 14000; i++) {
    let line = lines[i];
    if (!line) continue;
    // Decode any hex
    line = line.replace(/<([0-9A-Fa-f\s]+)>/g, (match, hexContent) => {
        const hexes = hexContent.match(/.{1,4}/g) || [];
        let s = '';
        for (const h of hexes) {
            const v = parseInt(h, 16);
            if (v === 0x013A) s += ':';
            else if (v === 0x0012) s += '/';
            else if (v === 0x001E) s += ';';
            else if (v === 0x00B3) s += '"';
            else if (v === 0x00B4) s += '"';
            else if (v === 0x000B || v === 0x000C || v === 0x0015 || v === 0x0011 || v === 0x0018 || v === 0x0083 || v === 0x000F || v === 0x00AB || v === 0x0087) s += ' ';
            else if (v >= 3 && v <= 126) s += String.fromCharCode(v + 0x1D);
            else s += `[${h}]`;
        }
        return s;
    });

    line = line.replace(/\d+\.?\d*\s+\d+\.?\d*\s+Tm/g, '')
               .replace(/\[\((.*?)\)[\d\s\-\(\)]*\]\s*TJ/g, '$1')
               .replace(/\/F\d+\s+\d+\.?\d*\s+Tf/g, '')
               .replace(/ET|BT/g, '');

    let trimmed = line.trim();
    if (!trimmed) continue;
    if (/^[\d\.\s\/\*qQrgRGeEMCBDCWnf]+$/.test(trimmed)) continue;
    if (trimmed.startsWith('/MCID') || trimmed.startsWith('EMC') || trimmed.startsWith('/P')) continue;
    out.push(`L${i}: ${trimmed}`);
}

fs.writeFileSync('scratch/all_table_items.txt', out.join('\n'));
console.log('Saved', out.length, 'lines to scratch/all_table_items.txt');
