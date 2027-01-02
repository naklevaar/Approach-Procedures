const fs = require('fs');
const readline = require('readline');

async function inspectRightChildren() {
    const targets = new Set(['1584466639652109597', '4784800317116722788']);
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const blocks = new Map();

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

    const goIds = new Set();
    for (const [id, text] of blocks.entries()) {
        const m = text.match(/m_GameObject: {fileID: (\d+)}/);
        if (m) goIds.add(m[1]);
        console.log(`Child transform ${id} -> GO ${m ? m[1] : 'null'}`);
    }

    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (goIds.has(currentId)) {
                console.log(`\n=== Child GO &${currentId} ===\n`, currentBlock.join('\n'));
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
}

inspectRightChildren();
