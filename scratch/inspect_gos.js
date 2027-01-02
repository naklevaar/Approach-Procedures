const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findBlock(id) {
    const idx = sceneContent.indexOf(`&${id}`);
    if (idx !== -1) {
        console.log(`=== Block &${id} ===`);
        console.log(sceneContent.substring(idx, idx + 800));
    } else {
        console.log(`Block &${id} NOT FOUND`);
    }
}

findBlock('7375586283781056519'); // GameObject of nextButton
findBlock('1990452086');          // GameObject of startBtn
