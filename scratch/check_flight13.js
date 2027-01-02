const fs = require('fs');
const readline = require('readline');

async function checkFlight13() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    let goBlock = null;

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.join('\n').includes('m_Name: Low Poly Filler Flight_13')) {
                goBlock = { id: currentId, header: currentHeader, lines: currentBlock };
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (currentBlock.join('\n').includes('m_Name: Low Poly Filler Flight_13')) {
        goBlock = { id: currentId, header: currentHeader, lines: currentBlock };
    }

    if (!goBlock) {
        console.log('Low Poly Filler Flight_13 not found');
        return;
    }
    console.log('Flight 13 GO:\n', goBlock.lines.join('\n'));

    // Check components
    const compIds = goBlock.lines.filter(l => l.includes('- component:')).map(l => l.match(/fileID: (\d+)/)[1]);
    console.log('Components of Flight 13:', compIds);

    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const compBlocks = new Map();

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (compIds.includes(currentId)) {
                compBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (compIds.includes(currentId)) {
        compBlocks.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    for (const [cId, b] of compBlocks.entries()) {
        console.log(`\n=== Comp ${cId} (${b.header.trim()}) ===`);
        for (const l of b.lines) {
            if (l.includes('m_Name:') || l.includes('m_LocalPosition:') || l.includes('m_LocalRotation:') || l.includes('m_Script:')) {
                console.log('   ' + l.trim());
            }
        }
    }
}

checkFlight13();
