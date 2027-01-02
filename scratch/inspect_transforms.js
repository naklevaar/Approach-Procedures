const fs = require('fs');
const readline = require('readline');

async function inspectTransforms() {
    // Find the GameObject and Transform blocks for each
    const goIds = [
        '1730436712', // Aircraft_start_point
        '1578540083', // Middle_point
        '287284274',  // End_point
    ];

    // And find GameObjects for TutorialObjects:
    // 978683842 (Sphere_1)
    // 63926323 (Sphere_2)
    // 41723587 (RVR_Trigger_2)
    // 865221060 (VOR_Scene13_1)
    // 424261869 (VOR_Scene13_2)
    const tutIds = ['978683842', '63926323', '41723587', '865221060', '424261869'];

    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const tutMap = new Map();

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (tutIds.includes(currentId)) {
                tutMap.set(currentId, currentBlock.join('\n'));
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (tutIds.includes(currentId)) {
        tutMap.set(currentId, currentBlock.join('\n'));
    }

    for (const [id, text] of tutMap.entries()) {
        const m = text.match(/m_GameObject: {fileID: (\d+)}/);
        if (m) goIds.push(m[1]);
        console.log(`TutObj ${id} -> GO ${m ? m[1] : 'null'}`);
    }

    // Now find the transforms for all goIds
    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const goMap = new Map();

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (goIds.includes(currentId)) {
                goMap.set(currentId, currentBlock.join('\n'));
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (goIds.includes(currentId)) {
        goMap.set(currentId, currentBlock.join('\n'));
    }

    const transIds = [];
    for (const [id, text] of goMap.entries()) {
        const nameMatch = text.match(/m_Name: (.*)/);
        const compMatch = text.match(/component: {fileID: (\d+)}/);
        if (compMatch) {
            transIds.push({ goId: id, name: nameMatch ? nameMatch[1] : '', transId: compMatch[1] });
        }
    }
    console.log('Transforms to inspect:', transIds);

    // Scan for transform blocks
    const targetTrans = new Set(transIds.map(t => t.transId));
    const rl3 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    const transBlocks = new Map();

    for await (const line of rl3) {
        if (line.startsWith('--- !u!')) {
            if (targetTrans.has(currentId)) {
                transBlocks.set(currentId, currentBlock.join('\n'));
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (targetTrans.has(currentId)) {
        transBlocks.set(currentId, currentBlock.join('\n'));
    }

    for (const t of transIds) {
        const tb = transBlocks.get(t.transId);
        console.log(`\n=== Object: ${t.name} (GO ${t.goId}, Trans ${t.transId}) ===`);
        if (tb) {
            const pos = tb.match(/m_LocalPosition: (.*)/);
            const rot = tb.match(/m_LocalRotation: (.*)/);
            const father = tb.match(/m_Father: {fileID: (\d+)}/);
            console.log(`   Position: ${pos ? pos[1] : 'none'}`);
            console.log(`   Father: ${father ? father[1] : 'none'}`);
        }
    }
}

inspectTransforms();
