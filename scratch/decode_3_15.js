const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Find 3.15 in raw
let idx = 0;
while ((idx = raw.indexOf('3.15', idx)) !== -1) {
    console.log('Found 3.15 at', idx);
    const snippet = raw.substring(Math.max(0, idx - 200), Math.min(raw.length, idx + 2500));
    const decodedSnippet = snippet.replace(/<([0-9A-Fa-f\s]+)>/g, (match, hexContent) => {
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

    const cleaned = decodedSnippet.replace(/\d+\.?\d*\s+\d+\.?\d*\s+Tm/g, '')
                                 .replace(/\[\((.*?)\)[\d\s\-\(\)]*\]\s*TJ/g, '$1')
                                 .replace(/\/F\d+\s+\d+\.?\d*\s+Tf/g, '')
                                 .replace(/ET|BT/g, '');
    console.log(cleaned);
    idx += 4;
}
