const fs = require('fs');
const readline = require('readline');

async function findAllNextButtons() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    const buttons = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            const text = currentBlock.join('\n');
            if (text.includes('Button') && (text.includes('Next') || text.includes('next') || text.includes('Forward') || text.includes('forward'))) {
                buttons.push({ id: currentId, header: currentHeader, lines: currentBlock });
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    console.log('Found', buttons.length, 'possible next button blocks');
    for (const b of buttons) {
        console.log(`\n=== Block &${b.id} (${b.header.trim()}) ===`);
        for (const l of b.lines) {
            if (l.includes('m_Name:') || l.includes('objectId:') || l.includes('m_IsActive:') || l.includes('m_Interactable:')) {
                console.log('   ' + l.trim());
            }
        }
    }
}

findAllNextButtons();
