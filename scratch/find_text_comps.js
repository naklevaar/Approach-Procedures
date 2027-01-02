const fs = require('fs');
const readline = require('readline');

async function findTransforms() {
    const targets = new Set(['781041021', '488151893', '1467670247', '1251104347']);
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

    const textGoIds = new Set();
    for (const [id, b] of found.entries()) {
        const goLine = b.lines.find(l => l.includes('m_GameObject:'));
        const goId = goLine ? goLine.match(/fileID: (\d+)/)[1] : null;
        if (goId) textGoIds.add(goId);
        console.log(`Transform ${id}: GO ${goId}`);
    }

    // Now scan for these text GoIds and their components
    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const goBlocks = new Map();

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (textGoIds.has(currentId)) {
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
    if (textGoIds.has(currentId)) {
        goBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    const compIds = new Set();
    for (const [id, b] of goBlocks.entries()) {
        const nameLine = b.lines.find(l => l.includes('m_Name:'));
        console.log(`\nText GameObject ${id}: ${nameLine ? nameLine.trim() : ''}`);
        for (const l of b.lines) {
            const m = l.match(/component: {fileID: (\d+)}/);
            if (m) compIds.add(m[1]);
        }
    }

    // Scan for components
    const rl3 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    for await (const line of rl3) {
        if (line.startsWith('--- !u!')) {
            if (compIds.has(currentId)) {
                const textLine = currentBlock.find(l => l.includes('m_text:') || l.includes('m_Text:'));
                if (textLine) {
                    console.log(`Comp ${currentId} (${currentHeader.trim()}): ${textLine.trim()}`);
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
}

findTransforms();
