const fs = require('fs');
const readline = require('readline');

async function searchNextBtn() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            const text = currentBlock.join('\n');
            if (text.includes('NextBtn') || text.includes('Next_Button') || text.includes('NextButton')) {
                console.log(`Found in &${currentId} (${currentHeader}):\n`, text);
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

searchNextBtn();
