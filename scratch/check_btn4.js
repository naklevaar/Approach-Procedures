const fs = require('fs');
const readline = require('readline');

async function checkButton4() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId === '1704658005') {
                console.log('Button 1 (3) block:\n', currentBlock.join('\n'));
                break;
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

checkButton4();
