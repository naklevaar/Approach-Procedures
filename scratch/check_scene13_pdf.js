const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Find all occurrences of "13" in headings or bullet points
const lines = raw.split('\n');
for (let i = 0; i < lines.length; i++) {
    if (lines[i].includes('Scene 13') || lines[i].includes('Slide 13') || lines[i].includes('Scene_13') || lines[i].includes('Slide_013')) {
        console.log(`L${i}: ${lines[i]}`);
    }
}
