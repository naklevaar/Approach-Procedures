const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findBlock(id) {
    const idx = sceneContent.indexOf(`&${id}`);
    if (idx !== -1) {
        console.log(`=== Block &${id} ===`);
        console.log(sceneContent.substring(idx, idx + 400));
    }
}

findBlock('6421803745315387361');
findBlock('4550671827618957639');
