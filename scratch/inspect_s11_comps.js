const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findBlock(id) {
    const idx = sceneContent.indexOf(`&${id}\n`);
    if (idx !== -1) {
        console.log(`=== Block &${id} ===`);
        console.log(sceneContent.substring(idx, idx + 400));
    }
}

findBlock('383491525');
findBlock('383491526');
