// scratch/inspect_parents.js
const fs = require('fs');
const readline = require('readline');

async function findParents() {
    const fileStream = fs.createReadStream('Assets/Scenes/MainScene.unity');
    const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

    const targetIds = new Set(['1654916407', '1694411703', '277959359', '231925025']);

    let currentId = null;
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId && targetIds.has(currentId)) {
                console.log(`\n=== Parent Object ID: ${currentId} ===`);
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
        console.log(`\n=== Parent Object ID: ${currentId} ===`);
        console.log(currentBlock.join('\n'));
    }
}

findParents();
