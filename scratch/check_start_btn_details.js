const fs = require('fs');
const readline = require('readline');

async function checkStartBtnDetails() {
    // 1990452086 is the GO
    // component 1990452087 is RectTransform
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId === '1990452087') {
                console.log(`StartBtn Transform &${currentId}:\n`, currentBlock.join('\n'));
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

checkStartBtnDetails();
