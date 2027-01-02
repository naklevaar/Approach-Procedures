const fs = require('fs');
const readline = require('readline');

async function inspectButtonTextsAndImages() {
    // Buttons: 348713768, 1997949681, 1260272689, 1704658005
    // Their child transforms:
    // 348713769 child
    // 1997949682 child
    // 1260272690 child
    // 1704658006 child
    // Images: 297609418, 2039049039, 941773034

    // First find children of the button transforms
    const btnTransIds = ['348713769', '1997949682', '1260272690', '1704658006'];
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const textTransIds = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (btnTransIds.includes(currentId)) {
                for (const l of currentBlock) {
                    const m = l.match(/- {fileID: (\d+)}/);
                    if (m) textTransIds.push({ parent: currentId, child: m[1] });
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
    console.log('Button text transforms:', textTransIds);

    // Now scan for text transforms and their TextMeshPro / Text components, and image sprites
    const interestingIds = new Set([
        ...textTransIds.map(t => t.child),
        '297609418', '2039049039', '941773034',
        '348713768', '1997949681', '1260272689', '1704658005'
    ]);

    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const blocks = new Map();

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (interestingIds.has(currentId)) {
                blocks.set(currentId, { header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (interestingIds.has(currentId)) {
        blocks.set(currentId, { header: currentHeader, lines: currentBlock });
    }

    // Also get all components of the interesting objects
    const allCompIds = new Set();
    for (const [id, b] of blocks.entries()) {
        for (const l of b.lines) {
            const m = l.match(/component: {fileID: (\d+)}/);
            if (m) allCompIds.add(m[1]);
        }
    }

    const rl3 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const compBlocks = new Map();

    for await (const line of rl3) {
        if (line.startsWith('--- !u!')) {
            if (allCompIds.has(currentId)) {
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

    console.log('\n--- BUTTON & TEXT DETAILS ---');
    for (const item of textTransIds) {
        // find GameObject of child
        const childTransBlock = compBlocks.get(item.child);
        let childGoId = null;
        if (childTransBlock) {
            const m = childTransBlock.lines.find(l => l.includes('m_GameObject:'));
            if (m) childGoId = m.match(/fileID: (\d+)/)[1];
        }
        console.log(`Parent transform ${item.parent} -> child transform ${item.child} -> GO ${childGoId}`);
        // find text in compBlocks
        for (const [cId, cb] of compBlocks.entries()) {
            const textLine = cb.lines.find(l => l.includes('m_text:'));
            const goLine = cb.lines.find(l => l.includes(`m_GameObject: {fileID: ${childGoId}}`));
            if (textLine && goLine) {
                console.log(`   Text: ${textLine.trim()}`);
            }
        }
    }

    console.log('\n--- IMAGE DETAILS ---');
    for (const imgId of ['297609418', '2039049039', '941773034']) {
        const goBlock = blocks.get(imgId);
        const nameLine = goBlock ? goBlock.lines.find(l => l.includes('m_Name:')) : '';
        console.log(`Image GO ${imgId}: ${nameLine ? nameLine.trim() : ''}`);
        // find its Image component
        for (const [cId, cb] of compBlocks.entries()) {
            const goLine = cb.lines.find(l => l.includes(`m_GameObject: {fileID: ${imgId}}`));
            const spriteLine = cb.lines.find(l => l.includes('m_Sprite:'));
            const tutObjLine = cb.lines.find(l => l.includes('objectId:'));
            if (goLine && spriteLine) {
                console.log(`   Image comp ${cId} Sprite: ${spriteLine.trim()}`);
            }
            if (goLine && tutObjLine) {
                console.log(`   TutorialObject: ${tutObjLine.trim()}`);
            }
        }
    }
}

inspectButtonTextsAndImages();
