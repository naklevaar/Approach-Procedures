const fs = require('fs');

const raw = fs.readFileSync('scratch/pdf_text.txt', 'utf-8');

// Let's decode hex in raw text and search for slide 13 or related topics
// We know from earlier that the summary table had:
// 12: Racetrack ends aligned with runway centreline (3.12)
// 13: Add missing missed-approach phase annotations (3.13)
// 14: Chart buttons : Plan / Form / Profile; fix wrong labels (3.14)
// 15: RNAV waypoints farther apart, realistic geometry (3.15)
// 16: OCA/OCH on clear (non-foggy) scene (3.6)
// 17: Autofill only when user needs help (3.7)
// 18: Fix 80/260 path continuity (3.11)
// 19: Correct scene/page counter (4.2)

// Wait, let's see which section of the PDF talks about Slide 13 or the final slide!
const terms = ['Slide 13', 'Scene 13', 'Scene_13', '3.13', '3.16', '3.17', 'RVR', 'Category', 'Minima', 'OCA/OCH'];
for (const term of terms) {
    let idx = 0;
    let count = 0;
    while ((idx = raw.indexOf(term, idx)) !== -1 && count < 5) {
        console.log(`Found "${term}" at ${idx}`);
        const snippet = raw.substring(Math.max(0, idx - 100), Math.min(raw.length, idx + 200));
        console.log(snippet.replace(/\n\s*\n/g, '\n'));
        idx += term.length;
        count++;
    }
}
