const fs = require('fs');
const path = 'Assets/Project Files/Audio_clips/Slide_01';

// Check file sizes
fs.readdirSync(path).filter(f => f.endsWith('.mp3')).forEach(f => {
    const stat = fs.statSync(path + '/' + f);
    console.log(`${f}: ${stat.size} bytes`);
});
