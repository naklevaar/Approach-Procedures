const fs = require('fs');

const sceneContent = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const regexes = [/Scene_11_UI/i, /UI_text/i, /UI_Image/i];

for (const r of regexes) {
    const match = sceneContent.match(r);
    if (match) {
        console.log(`Matched ${r} at index ${match.index}:`);
        console.log(sceneContent.substring(Math.max(0, match.index - 200), match.index + 400));
    } else {
        console.log(`No match for ${r}`);
    }
}
