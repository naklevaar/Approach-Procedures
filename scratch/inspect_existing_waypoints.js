// scratch/inspect_existing_waypoints.js
const fs = require('fs');
const readline = require('readline');

async function findTransforms() {
    const fileStream = fs.createReadStream('Assets/Scenes/MainScene.unity');
    const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

    const targetIds = new Set([
        '680679082', '854806067', '1789547056', // Base turn
        '1380254572', '1347306017', // Holding turn
        '838603224', '1791589544', '1717046723', '584826253', '1205344321', // 45 turn
        '266631736', '654817277', '929725842', '1520327354', '355514802' // 80 turn
    ]);

    let currentId = null;
    let currentBlock = [];
    let isTransform = false;

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId && targetIds.has(currentId)) {
                console.log(`\n=== Object ID: ${currentId} ===`);
                console.log(currentBlock.join('\n'));
            }
            currentBlock = [line];
            const match = line.match(/--- !u!\d+ &(\d+)/);
            currentId = match ? match[1] : null;
            isTransform = false;
        } else {
            currentBlock.push(line);
        }
    }
    if (currentId && targetIds.has(currentId)) {
        console.log(`\n=== Object ID: ${currentId} ===`);
        console.log(currentBlock.join('\n'));
    }
}

findTransforms();
