const fs = require('fs');
let content = fs.readFileSync('Assets/Scenes/MainScene.unity', 'utf8');

const clips = [
  '{fileID: 8300000, guid: 092bc98827977c74f943025f390b0e7f, type: 3}',
  '{fileID: 8300000, guid: 4d52b778a88ba0b4ea18f340c88bea18, type: 3}',
  '{fileID: 8300000, guid: 6cf7f546acf70a444aeea6bb44671554, type: 3}',
  '{fileID: 8300000, guid: ad9ea59127300de449262a2f96bd8148, type: 3}'
];

const texts = [
  'A/C flies outbound on designated course (here, 070°)',
  'Turns to the prescribed side by 45° (here, 025°) and continues for 1 minute (timed procedure).',
  'Executes a 180° turn (here, 205°) to intercept inbound course.',
  'This is essential for establishing on final approach course (here, 250°)'
];

const idx = content.indexOf('&1425996629\n');
const endIdx = content.indexOf('  - setName: 80 degree turn', idx);
let block = content.substring(idx, endIdx);

if (!block.includes('legUIText:')) {
  let segIdx = 0;
  block = block.replace(/(curveResolution: \d+)/g, (match) => {
    if (segIdx < 4) {
      const extra = '\n      legUIText: "' + texts[segIdx] + '"\n      leg3DText: {fileID: 0}\n      voiceOverClip: ' + clips[segIdx] + '\n      defaultDuration: 6';
      segIdx++;
      return match + extra;
    }
    return match;
  });
  content = content.substring(0, idx) + block + content.substring(endIdx);
  fs.writeFileSync('Assets/Scenes/MainScene.unity', content);
  console.log('Successfully serialized legUIText and voiceOverClips into MainScene.unity!');
} else {
  console.log('Already serialized.');
}
