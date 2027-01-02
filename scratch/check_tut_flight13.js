const fs = require('fs');
const readline = require('readline');

async function checkTutFlight13() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentBlock.join('\n').includes('Low Poly Filler Flight_13')) {
                console.log(`Found in &${currentId} (${currentHeader}):\n`, currentBlock.join('\n'));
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

checkTutFlight13();
