const fs = require('fs');
const readline = require('readline');

async function checkButtonText() {
    // 41723586 is RectTransform of RVR_Trigger (1)
    const rl = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    let currentHeader = '';
    let currentId = '';
    let currentBlock = [];
    let childTransId = '';

    for await (const line of rl) {
        if (line.startsWith('--- !u!')) {
            if (currentId === '41723586') {
                for (const l of currentBlock) {
                    const m = l.match(/- {fileID: (\d+)}/);
                    if (m) childTransId = m[1];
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
    console.log('Button child transform ID:', childTransId);

    // Find that child transform and its TMP text
    const rl2 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];
    let childGoId = '';

    for await (const line of rl2) {
        if (line.startsWith('--- !u!')) {
            if (currentId === childTransId) {
                const m = currentBlock.join('\n').match(/m_GameObject: {fileID: (\d+)}/);
                if (m) childGoId = m[1];
            }
            currentHeader = line;
            const m = line.match(/&(\d+)/);
            currentId = m ? m[1] : '';
            currentBlock = [line];
        } else {
            currentBlock.push(line);
        }
    }
    console.log('Button child GameObject ID:', childGoId);

    // Scan for TMP text of childGoId
    const rl3 = readline.createInterface({
        input: fs.createReadStream('Assets/Scenes/MainScene.unity'),
        crlfDelay: Infinity
    });

    currentHeader = '';
    currentId = '';
    currentBlock = [];

    for await (const line of rl3) {
        if (line.startsWith('--- !u!')) {
            const text = currentBlock.join('\n');
            if (text.includes(`m_GameObject: {fileID: ${childGoId}}`) && text.includes('m_text:')) {
                console.log('TMP component:', currentBlock.find(l => l.includes('m_text:')));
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

checkButtonText();
