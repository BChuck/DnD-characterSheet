# Campaign Journal

Edit editor.js here, then run `npm ci` and `npm run build` in this directory on Windows x64. Commit the bundled wwwroot/journal.js so no runtime Node installation or CDN access is necessary. Include the dependency licenses with the portable package.

The portable launcher serves one opaque Yjs document per party via /__journal/{id}. The id is stored in the party inventory and follows party renames. Each page is a separate Y.XmlFragment. The pages map stores titles. The editor merges updates locally and retries revision conflicts. The host keeps a .previous snapshot next to the current .yjs file. Character backups are separate. For a complete backup, follow START HERE.txt.

The standalone development server has no shared journal endpoint. In this mode the journal uses IndexedDB and browser tabs on the same origin. Test cross-device collaboration with the portable launcher.
