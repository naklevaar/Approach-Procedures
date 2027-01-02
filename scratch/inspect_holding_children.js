// scratch/inspect_holding_children.js
const fs = require('fs');
const readline = require('readline');

async function findHoldingChildren() {
    const fileStream = fs.createReadStream('Assets/Scenes/MainScene.unity');
    const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

    const targetIds = new Set(['1380254572', '199097610', '1977593761', '1347306017', '1566001437', '388570152']);

    let currentId = null;
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId && targetIds.has(currentId)) {
                console.log(`\n=== Holding Child ID: ${currentId} ===`);
                console.log(currentBlock.join('\n'));
            }
            currentBlock = [line];
            const match = line.match(/--- !u!\d+ &(\d+)/);
            currentId = match ? match[1] : null;
        } else {
            currentBlock.push(line);
        }
    }
    if (currentId && targetIds.has(currentId)) {
        console.log(`\n=== Holding Child ID: ${currentId} ===`);
        console.log(currentBlock.join('\n'));
    }
}

findHoldingChildren();
