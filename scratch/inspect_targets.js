const fs = require('fs');
const readline = require('readline');

async function inspectFullHierarchy() {
    // We want to find:
    // 1278232430 (RectTransform of Scene 12)
    // 1278232431, 1278232432
    // 2104849571 (RectTransform of Scene_12_Images)
    // and all their children

    const targets = new Set([
        '1278232429', '1278232430', '1278232431', '1278232432',
        '2104849570', '2104849571', '2104849572', '2104849573', '2104849574'
    ]);

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const savedBlocks = new Map();

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId && targets.has(currentId)) {
                savedBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (currentId && targets.has(currentId)) {
        savedBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    console.log('Saved blocks for targets:', [...savedBlocks.keys()]);
    for (const [id, b] of savedBlocks.entries()) {
        console.log(`\n=== ID ${id} (${b.header}) ===`);
        console.log(b.lines.join('\n'));
    }
}

inspectFullHierarchy();
