const fs = require('fs');
const readline = require('readline');

async function inspectLine() {
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let lineNum = 0;
    let targetLines = [];
    for await (const line of rl) {
        lineNum++;
        if (lineNum >= 151655 && lineNum <= 151685) {
            targetLines.push(`${lineNum}: ${line}`);
        }
    }
    console.log(targetLines.join('\n'));
}

inspectLine();
