const fs = require('fs');
const readline = require('readline');

async function inspectNextBtnHierarchy() {
    // 7375586283781056519 is NextBtn GameObject
    // Transform is 3900570868354429309
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const blocks = new Map();
    const targets = new Set(['7375586283781056519', '3900570868354429309', '2184991664675498656']);

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (targets.has(currentId)) {
                blocks.set(currentId, currentBlock.join('\n'));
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
        blocks.set(currentId, currentBlock.join('\n'));
    }

    for (const [id, text] of blocks.entries()) {
        console.log(`\n=== &${id} ===\n`, text);
    }

    // Now find father of 3900570868354429309
    const transText = blocks.get('3900570868354429309');
    const fatherMatch = transText ? transText.match(/m_Father: {fileID: (\d+)}/) : null;
    console.log('Father transform ID:', fatherMatch ? fatherMatch[1] : 'none');
}

inspectNextBtnHierarchy();
