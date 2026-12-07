// ImageShack by Palmine (github.com/Palmine38) & antquu (github.com/antquu)
// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copies the text of the website pages into Contenu/*.xml for the app.
// Usage: node outils/extraire.mjs <path to the Imageshack site>
import fs from 'node:fs';
import path from 'node:path';

const site = process.argv[2] || '../Imageshack';
const sortie = path.join(path.dirname(new URL(import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1')), '..', 'Contenu');
const PAGES = {
  'index.html': 'accueil', 'how-it-works.html': 'comment', 'help.html': 'aide', 'terms.html': 'conditions',
  'privacy.html': 'vie-privee', 'sitemap.html': 'plan', '404.html': 'introuvable', 'thanks.html': 'merci',
  'antoineadam/index.html': 'souvenir',
};
const ENTITES = { nbsp: 160, middot: 183, mdash: 8212, ndash: 8211, raquo: 187, laquo: 171, hellip: 8230, rsquo: 8217, lsquo: 8216, ldquo: 8220, rdquo: 8221, copy: 169, eacute: 233, egrave: 232, agrave: 224, ccedil: 231, minus: 8722, times: 215, larr: 8592, rarr: 8594 };
const VIDES = ['br', 'img', 'input', 'hr', 'meta', 'link', 'source'];

for (const [fichier, nom] of Object.entries(PAGES)) {
  let html = fs.readFileSync(path.join(site, fichier), 'utf8');
  const m = /<section id="col-centre">([\s\S]*?)<\/section>\s*(?:<aside id="col-droite">|<\/main>)/.exec(html);
  if (!m) throw new Error('col-centre introuvable dans ' + fichier);
  let x = m[1].replace(/<script[\s\S]*?<\/script>/g, '').replace(/<template[\s\S]*?<\/template>/g, '');
  x = x.replace(/&([a-z]+);/gi, (s, e) => (['amp', 'lt', 'gt', 'quot', 'apos'].includes(e) ? s : ENTITES[e] ? `&#${ENTITES[e]};` : (() => { throw new Error(`&${e}; dans ${fichier}`); })()));
  // Attributes without a value, then void elements closed the XML way
  x = x.replace(/<([a-z0-9]+)((?:\s+[^\s=>\/]+(?:="[^"]*")?)*)\s*(\/?)>/gi, (s, tag, attrs, fin) => {
    const a = [...attrs.matchAll(/\s+([^\s=>\/]+)(?:="([^"]*)")?/g)].map((m) => ` ${m[1]}="${m[2] ?? ''}"`).join('');
    return `<${tag}${a}${VIDES.includes(tag.toLowerCase()) || fin ? ' /' : ''}>`;
  });
  fs.writeFileSync(path.join(sortie, nom + '.xml'), `<?xml version="1.0" encoding="utf-8"?>\n<!-- Copied from the ImageShack website (${fichier}) by outils/extraire.mjs -->\n<page>${x}</page>\n`);
  console.log(nom);
}

// Messages of the "Remembering Ant." page
const src = fs.readFileSync(path.join(site, 'souvenirs.js'), 'utf8');
const tableau = /const MESSAGES = (\[[\s\S]*?\n  \]);/.exec(src)[1];
const messages = Function('return ' + tableau)();
fs.writeFileSync(path.join(sortie, 'souvenirs.json'), JSON.stringify(messages, null, 1));
console.log('souvenirs', messages.length);
