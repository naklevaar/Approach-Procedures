const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '1965743757';
const idx = sceneContent.indexOf(`&${targetId}`);
console.log(sceneContent.substring(idx, idx + 1000));

const targetId2 = '1965743761';
const idx2 = sceneContent.indexOf(`&${targetId2}`);
console.log(sceneContent.substring(idx2, idx2 + 1000));
