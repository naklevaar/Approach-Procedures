const fs = require('fs');
const readline = require('readline');

async function verifyFinalSlide13() {
    const targets = new Set(['1578540085', '1878920488']);
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (targets.has(currentId)) {
                console.log(`\n=== &${currentId} (${currentHeader.trim()}) ===`);
                for (const l of currentBlock) {
                    if (l.includes('m_LocalPosition:') || l.includes('m_text:') || l.includes('m_enableAutoSizing:')) {
                        console.log('   ' + l.trim());
                    }
                }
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
        console.log(`\n=== &${currentId} (${currentHeader.trim()}) ===`);
        for (const l of currentBlock) {
            if (l.includes('m_LocalPosition:') || l.includes('m_text:') || l.includes('m_enableAutoSizing:')) {
                console.log('   ' + l.trim());
            }
        }
    }
}

verifyFinalSlide13();
