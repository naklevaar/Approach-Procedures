const fs = require('fs');
const readline = require('readline');

async function inspectButtonSizes() {
    const targets = new Set([
        '348713769', '1997949682', '1260272690',
        '781041021', '1251104347', '488151893',
        '781041022', '1251104348', '488151894'
    ]);

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const found = new Map();

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (targets.has(currentId)) {
                found.set(currentId, { header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (targets.has(currentId)) {
        found.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    for (const [id, b] of found.entries()) {
        console.log(`\n=== ID ${id} (${b.header.trim()}) ===`);
        for (const l of b.lines) {
            if (l.includes('m_SizeDelta:') || l.includes('m_AnchoredPosition:') ||
                l.includes('m_fontSize:') || l.includes('m_enableAutoSizing:') ||
                l.includes('m_fontSizeMin:') || l.includes('m_fontSizeMax:') ||
                l.includes('m_text:')) {
                console.log('   ' + l.trim());
            }
        }
    }
}

inspectButtonSizes();
