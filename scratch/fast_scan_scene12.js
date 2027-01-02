const fs = require('fs');
const readline = require('readline');

async function scan() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentBlock = [];
    let interestedBlocks = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.length > 0) {
                checkBlock(currentHeader, currentBlock, interestedBlocks);
            }
            currentHeader = line;
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    if (currentBlock.length > 0) {
        checkBlock(currentHeader, currentBlock, interestedBlocks);
    }

    console.log('Found', interestedBlocks.length, 'matching blocks');
    for (const b of interestedBlocks) {
        console.log('--- BLOCK:', b.header);
        console.log(b.lines.slice(0, 15).join('\n'));
    }
}

function checkBlock(header, lines, list) {
    const text = lines.slice(0, 10).join('\n');
    if (text.includes('m_Name: Scene 12') || 
        text.includes('m_Name: Scene_12_Images') || 
        text.includes('Button 12_') ||
        text.includes('&1278232429') ||
        text.includes('&2104849570')) {
        list.push({ header, lines });
    }
}

scan();
