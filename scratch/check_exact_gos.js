const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

function checkGo(id) {
    const idx = sceneContent.indexOf(`&${id}\nGameObject:`);
    if (idx !== -1) {
        console.log(`Found GO &${id} at char ${idx}:`);
        console.log(sceneContent.substring(idx, idx + 350));
    } else {
        console.log(`GO &${id} NOT found`);
    }
}

checkGo('1841522683'); // MissedApproachFlightController
checkGo('1425996630'); // Wait, earlier was it 1425996630 or another id? Let's check!
