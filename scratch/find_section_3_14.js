const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Find occurrences of 3.14
let pos = 0;
while ((pos = raw.indexOf('3.14', pos)) !== -1) {
    console.log('Found 3.14 at position', pos);
    // Print around pos
    const snippet = raw.substring(Math.max(0, pos - 500), Math.min(raw.length, pos + 2500));
    // Let's decode any hex strings [<...>] in snippet
    const decodedSnippet = snippet.replace(/<([0-9A-Fa-f\s]+)>/g, (match, hexContent) => {
        const hexes = hexContent.match(/.{1,4}/g) || [];
        let s = '';
        for (const h of hexes) {
            const v = parseInt(h, 16);
            if (v === 0x013A) s += ':';
            else if (v === 0x0012) s += '/';
            else if (v === 0x001E) s += ';';
            else if (v === 0x000B || v === 0x000C || v === 0x0015 || v === 0x0011 || v === 0x0018 || v === 0x0083 || v === 0x000F || v === 0x00AB) s += '?';
            else if (v >= 3 && v <= 126) s += String.fromCharCode(v + 0x1D);
            else s += `[${h}]`;
        }
        return s;
    });
    // Strip pdf formatting tokens
    const cleaned = decodedSnippet.replace(/\d+\.?\d*\s+\d+\.?\d*\s+Tm/g, '')
                                 .replace(/\[\((.*?)\)[\d\s\-\(\)]*\]\s*TJ/g, '$1')
                                 .replace(/\/F\d+\s+\d+\.?\d*\s+Tf/g, '')
                                 .replace(/ET|BT/g, '');
    console.log('--- SNIPPET ---');
    console.log(cleaned);
    pos += 4;
}
