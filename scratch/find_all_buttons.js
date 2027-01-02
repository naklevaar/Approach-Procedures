const fs = require('fs');
const readline = require('readline');

async function findAllButtons() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const buttonGoIds = new Set();

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.join('\n').includes('UnityEngine.UI::UnityEngine.UI.Button')) {
                const goMatch = currentBlock.join('\n').match(/m_GameObject: {fileID: (\d+)}/);
                if (goMatch) buttonGoIds.add(goMatch[1]);
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }

    console.log('Total button GameObjects in MainScene:', buttonGoIds.size);

    // Now find their names
    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (buttonGoIds.has(currentId)) {
                const name = currentBlock.find(l => l.includes('m_Name:'));
                const active = currentBlock.find(l => l.includes('m_IsActive:'));
                console.log(`Button GO &${currentId}: ${name ? name.trim() : ''} | ${active ? active.trim() : ''}`);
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

findAllButtons();
