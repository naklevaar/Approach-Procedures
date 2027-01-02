const fs = require('fs');

const path = 'Assets/Project Files/Scripts/ScriptableObjects/TutorialSequence.asset';
let content = fs.readFileSync(path, 'utf-8');

// Fix rootSlide to Slide_001
content = content.replace(
    'rootSlide: {fileID: 11400000, guid: a2632b690012fa941a4a03687955a56a, type: 2}',
    'rootSlide: {fileID: 11400000, guid: 436cc0d5705d8664e97ce3f4e419277b, type: 2}'
);

// Remove duplicate Slide_003 (guid 0cf33ed9a8859544b90217d1016456d4) between Scene_10 and Scene_11
// We find the block containing Scene_10, then duplicate Slide_003, then Scene_11
const oldSeq = `  - {fileID: 11400000, guid: ad1fea577bca73449b258f5d1125fe6e, type: 2}
  - {fileID: 11400000, guid: 0cf33ed9a8859544b90217d1016456d4, type: 2}
  - {fileID: 11400000, guid: 9f98fb9c00f16ae4ea4772ac2b5e8b57, type: 2}`;

const newSeq = `  - {fileID: 11400000, guid: ad1fea577bca73449b258f5d1125fe6e, type: 2}
  - {fileID: 11400000, guid: 9f98fb9c00f16ae4ea4772ac2b5e8b57, type: 2}`;

if (content.includes(oldSeq)) {
    content = content.replace(oldSeq, newSeq);
    console.log('Removed duplicate Slide_003 from allSlides');
} else {
    // Try with CRLF
    const oldSeqCRLF = oldSeq.replace(/\n/g, '\r\n');
    const newSeqCRLF = newSeq.replace(/\n/g, '\r\n');
    if (content.includes(oldSeqCRLF)) {
        content = content.replace(oldSeqCRLF, newSeqCRLF);
        console.log('Removed duplicate Slide_003 (CRLF) from allSlides');
    } else {
        console.warn('Could not match sequence block to remove duplicate Slide_003');
    }
}

fs.writeFileSync(path, content, 'utf-8');
console.log('TutorialSequence.asset updated.');
