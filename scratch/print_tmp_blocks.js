const fs = require('fs');
const readline = require('readline');

async function printFullTmpBlocks() {
    const targets = new Set(['781041022', '1251104348', '488151894']);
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
                console.log(`\n=== TMP BLOCK &${currentId} ===`);
                console.log(currentBlock.join('\n'));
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
        console.log(`\n=== TMP BLOCK &${currentId} ===`);
        console.log(currentBlock.join('\n'));
    }
}

printFullTmpBlocks();
