const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

// Find Runway in scene
const idx = sceneContent.indexOf('m_Name: CAT2 Runway-2\n') !== -1 
    ? sceneContent.indexOf('m_Name: CAT2 Runway-2\n')
    : sceneContent.indexOf('Runway');

if (idx !== -1) {
    console.log(sceneContent.substring(Math.max(0, idx - 400), idx + 800));
} else {
    console.log('Runway not found by name');
}
