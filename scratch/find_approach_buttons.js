const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function findTutorialObject(objectId) {
    const regex = new RegExp(`objectId: ${objectId.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\n`, 'g');
    let match;
    while ((match = regex.exec(sceneContent)) !== null) {
        const start = Math.max(0, match.index - 800);
        const end = Math.min(sceneContent.length, match.index + 800);
        console.log(`=== Found TutorialObject: ${objectId} ===`);
        console.log(sceneContent.substring(start, end));
    }
}

findTutorialObject(' Precision Approach');
findTutorialObject('Approach with Vertical Guidance');
findTutorialObject('Non-Precision Approach');
