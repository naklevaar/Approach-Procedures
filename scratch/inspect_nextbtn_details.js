const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findBlock(id) {
    const idx = sceneContent.indexOf(`&${id}`);
    if (idx !== -1) {
        console.log(`=== Block &${id} ===`);
        console.log(sceneContent.substring(idx, idx + 800));
    }
}

findBlock('7375586283781056520'); // MonoBehaviour on NextBtn
findBlock('3900570868354429309'); // RectTransform of NextBtn
