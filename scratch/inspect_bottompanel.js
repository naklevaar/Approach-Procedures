const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const targetId = '5631179531668964051';
const idx = sceneContent.indexOf(`&${targetId}`);
console.log(sceneContent.substring(idx, idx + 800));
