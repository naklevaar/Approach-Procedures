const fs = require('fs');
const readline = require('readline');

async function inspectChildren() {
    const targets = new Set([
        '348713769', '1997949682', '1260272690', '1704658006', // Button transforms
        '297609419', '2039049040', '941773035' // Image transforms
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

    const goTargets = new Set();
    console.log('--- BUTTON & IMAGE TRANSFORMS ---');
    for (const [id, b] of savedBlocks.entries()) {
        const goLine = b.lines.find(l => l.includes('m_GameObject:'));
        const m = goLine ? goLine.match(/fileID: (\d+)/) : null;
        if (m) goTargets.add(m[1]);
        const children = b.lines.filter(l => l.includes('- {fileID:'));
        console.log(`Transform ${id} -> GameObject ${m ? m[1] : 'none'}, Children: ${children.length}`);
    }

    // Now scan for GameObjects and their components
    console.log('\nScanning for GameObjects:', [...goTargets]);
    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    const goBlocks = new Map();
    currentHeader = '';
    currentId = '';
    currentBlock = [];

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (currentId && goTargets.has(currentId)) {
                goBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (currentId && goTargets.has(currentId)) {
        goBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    for (const [id, b] of goBlocks.entries()) {
        const nameLine = b.lines.find(l => l.includes('m_Name:'));
        console.log(`\nGameObject ${id}: ${nameLine ? nameLine.trim() : ''}`);
        const comps = b.lines.filter(l => l.includes('- component:'));
        console.log(`Components: ${comps.length}`);
    }
}

inspectChildren();
