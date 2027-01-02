const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find TutorialUIManager GameObject and its hierarchy
const mgrId = '6373695498247622672';
const idx = sceneContent.indexOf(`&${mgrId}`);
console.log(sceneContent.substring(idx, idx + 1500));
