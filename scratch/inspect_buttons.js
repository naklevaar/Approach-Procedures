const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findBlock(id) {
    const idx = sceneContent.indexOf(`&${id}`);
    if (idx !== -1) {
        console.log(`=== Block &${id} ===`);
        console.log(sceneContent.substring(idx, idx + 1200));
    } else {
        console.log(`Block &${id} NOT FOUND`);
    }
}

findBlock('2184991664675498656'); // nextButton
findBlock('1990452088');          // startBtn
