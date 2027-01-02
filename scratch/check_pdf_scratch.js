const fs = require('fs');
const path = 'C:/Users/affan/.gemini/antigravity-ide/brain/63383475-6383-4728-88e9-67bfd2414239/.user_uploaded/media_1792476083796.pdf';

// Check if pdf-parse is installed or read decompressed text if exists
const files = fs.readdirSync('scratch');
console.log('Scratch files:', files);

// Check if there is an extracted text file from previous tasks
for (const f of files) {
    if (f.endsWith('.txt') || f.endsWith('.json')) {
        console.log('Found:', f);
    }
}
