import { Editor } from '@tiptap/core';
import StarterKit from '@tiptap/starter-kit';
import Collaboration from '@tiptap/extension-collaboration';
import { TableKit } from '@tiptap/extension-table';
import Image from '@tiptap/extension-image';
import TaskList from '@tiptap/extension-task-list';
import TaskItem from '@tiptap/extension-task-item';
import * as Y from 'yjs';
import { IndexeddbPersistence } from 'y-indexeddb';
import mammoth from 'mammoth/mammoth.browser.js';
import DOMPurify from 'dompurify';

const uuid = () => Array.from(crypto.getRandomValues(new Uint8Array(16)), b => b.toString(16).padStart(2,'0')).join('');
const remote = Symbol('host');
const seed = 'campaign';
const limit = 16 * 1024 * 1024;
const imagePattern = /^data:image\/(png|gif|jpe?g|webp);base64,/i;
const safeImage = Image.extend({
    renderHTML({ HTMLAttributes }) {
        return ['img', { ...HTMLAttributes, src: imagePattern.test(HTMLAttributes.src) ? HTMLAttributes.src : undefined }];
    }
}).configure({allowBase64:true, inline:true});

// Changes are first persisted by IndexedDB. A stale PUT must fetch and merge
// the other tab's Yjs state before retrying. Never overwrite unseen edits.
function synchronize(doc, id, cache, status, people) {
    const tab = uuid();
    const endpoint = './__journal/' + id;
    let tag, timer, running, stopped = false, changes = 0, saved = 0, local = false;
    const channel = typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel('journal-' + id) : null;
    if (channel) channel.onmessage = event => Y.applyUpdate(doc, event.data, channel);
    const schedule = delay => {
        clearTimeout(timer);
        if (!stopped) timer = setTimeout(sync, delay);
    };
    doc.on('update', (update, origin) => {
        if (origin === remote || origin === cache) return;
        if (origin !== channel) channel?.postMessage(update);
        changes++;
        status.textContent = local ? 'Browser only' : 'Saving…';
        // Keep publishing while someone types continuously.
        if (!running && changes === saved + 1) schedule(350);
    });
    async function transfer() {
        if (local) return;
        const request = async body => {
            const headers = {'X-Journal-Tab':tab};
            if (tag) headers[body ? 'If-Match' : 'If-None-Match'] = tag;
            const res = await fetch(endpoint,{method:body?'PUT':'GET',headers,body,cache:'no-store',signal:AbortSignal.timeout(12000)});
            const count = res.headers.get('X-Journal-Readers');
            if (count) people.textContent = count + (count === '1' ? ' editor online' : ' editors online');
            return res;
        };
        if (!tag || saved === changes) {
            const res = await request();
            if (res.status === 304) { status.textContent = saved === changes ? 'Saved' : 'Saving…'; return; }
            if (!tag && (res.status === 404 || res.headers.get('Content-Type')?.includes('text/html'))) {
                local = true;
                status.textContent = 'Browser only · use the portable host to share across devices';
                return;
            }
            if (!res.ok || !res.headers.get('ETag') || !res.headers.has('X-Journal-Readers')) throw Error();
            const bytes = new Uint8Array(await res.arrayBuffer());
            if (bytes.length) Y.applyUpdate(doc,bytes,remote);
            if (!tag && Y.encodeStateVector(doc).length > 1) {
                // A cached document may contain work made while disconnected.
                const merged = Y.encodeStateAsUpdate(doc);
                if (merged.length !== bytes.length || !merged.every((v,i)=>bytes[i]===v)) changes++;
            }
            tag = res.headers.get('ETag');
        }
        if (saved !== changes) {
            const snapshot = Y.encodeStateAsUpdate(doc);
            if (snapshot.length > limit) {
                status.textContent = 'Over 16 MB · export your pages. Local edits are not shared.';
                return;
            }
            const sending = changes;
            const res = await request(snapshot);
            if (res.status === 412) { tag = null; status.textContent = 'Merging edits…'; return; }
            if (!res.ok || !res.headers.get('ETag')) throw Error();
            tag = res.headers.get('ETag');
            saved = sending;
        }
        status.textContent = saved === changes ? 'Saved' : 'Saving…';
    }
    function sync() {
        if (running) return running;
        let delay;
        running = transfer().catch(() => {
            status.textContent = changes === saved ? 'Disconnected · retrying…' : 'Pending sync · retrying…';
            people.textContent = '';
            delay = 3000;
        }).finally(() => {
            running = null;
            if (!local) schedule(delay ?? (saved !== changes ? 200 + Math.random()*250 : document.hidden ? 5500 : 1100));
        });
        return running;
    }
    const resume = () => { if (!document.hidden) sync(); };
    const warn = e => { if (!local && changes !== saved) { e.preventDefault(); e.returnValue = ''; } };
    window.addEventListener('beforeunload',warn);
    window.addEventListener('online',resume);
    document.addEventListener('visibilitychange',resume);
    sync();
    return async () => {
        stopped = true;
        clearTimeout(timer);
        window.removeEventListener('online',resume);
        window.removeEventListener('beforeunload',warn);
        document.removeEventListener('visibilitychange',resume);
        channel?.close();
        if (running) await running;
        if (!local && changes !== saved) await sync();
    };
}

async function wordContent(file) {
    if (!file.name.toLowerCase().endsWith('.docx') || file.size > 16*1024*1024)
        throw Error('Choose a .docx file up to 16 MB.');
    let omitted = 0;
    const converted = await mammoth.convertToHtml({arrayBuffer: await file.arrayBuffer()}, {
        externalFileAccess:false,
        convertImage:mammoth.images.imgElement(async image => {
            const src = 'data:'+image.contentType+';base64,'+await image.read('base64');
            if (imagePattern.test(src) && src.length < 3000000) return {src};
            omitted++;
            return {};
        })
    });
    const fragment = DOMPurify.sanitize(converted.value,{
        RETURN_DOM_FRAGMENT:true,
        ALLOWED_TAGS:['p','strong','em','s','u','a','ol','li','ul','table','tbody','tr','td','th','br','h1','h2','h3','h4','h5','h6','blockquote','img','sub','sup'],
        ALLOWED_ATTR:['href','src','alt','colspan','rowspan']
    });
    for (const node of fragment.querySelectorAll('img')) if (!imagePattern.test(node.getAttribute('src'))) node.remove();
    for (const link of fragment.querySelectorAll('a')) if (!/^(https?:|mailto:)/i.test(link.getAttribute('href'))) link.removeAttribute('href');
    const div=document.createElement('div');
    div.append(fragment);
    if (!div.textContent.trim() && !div.querySelector('img')) throw Error('No readable document content was found.');
    return { html:div.innerHTML, warnings:converted.messages.length + omitted };
}

// Blazor owns the host element. Keep the editable DOM and selection under
// ProseMirror's control so party refreshes never replace a user's caret.
export function openJournal(host, id) {
    host.innerHTML = `
        <div class="journal-controls">
            <button class="btn btn-outline-secondary new-page">+ New page</button>
            <button class="btn btn-primary import-word">Import Word (.docx)</button>
            <input type="file" hidden accept=".docx" aria-label="Word document">
            <button class="btn btn-outline-secondary export-page">Export page</button>
            <small class="readers"></small><small role="status">Opening…</small>
        </div>
        <div class="feedback" role="alert"></div>
        <div class="journal-layout">
            <aside><input class="form-control" type="search" aria-label="Search pages" placeholder="Search pages">
                <nav aria-label="Journal pages"></nav>
            </aside>
            <section class="paper">
                <input class="page-title" aria-label="Page title" maxlength="120" placeholder="Page title">
                <div class="tools" role="group" aria-label="Format notes"></div>
                <div class="editor"></div>
            </section>
        </div>`;
    const el = q => host.querySelector(q);
    const title=el('.page-title'), feedback=el('.feedback'), status=el('[role=status]'), search=el('[type=search]');
    const file=el('[type=file]'), tools=el('.tools'), panel=el('.journal-layout');
    const doc = new Y.Doc();
    const pages = doc.getMap('pages');
    const cache = new IndexeddbPersistence('campaign-journal-'+id,doc);
    let editor, current=seed, stop, closed=false;
    const pageName = key => pages.get(key) || (key===seed?'Campaign notes':'Untitled page');
    const buttons = [];
    const button = (label, description, command, active) => {
        const b = document.createElement('button');
        b.type='button';
        b.title=description;
        b.setAttribute('aria-label',description);
        b.textContent=label;
        b.onmousedown=e=>e.preventDefault();
        b.onclick=()=>command(editor.chain().focus()).run();
        if (active) buttons.push([b,active]);
        tools.append(b);
    };
    button('↶','Undo',c=>c.undo());
    button('↷','Redo',c=>c.redo());
    button('H1','Heading 1',c=>c.toggleHeading({level:1}),['heading',{level:1}]);
    button('H2','Heading 2',c=>c.toggleHeading({level:2}),['heading',{level:2}]);
    button('B','Bold',c=>c.toggleBold(),['bold']);
    button('I','Italic',c=>c.toggleItalic(),['italic']);
    button('U','Underline',c=>c.toggleUnderline(),['underline']);
    button('• List','Bullet list',c=>c.toggleBulletList(),['bulletList']);
    button('1. List','Numbered list',c=>c.toggleOrderedList(),['orderedList']);
    button('☑','Checklist',c=>c.toggleTaskList(),['taskList']);
    button('Table','Insert table',c=>c.insertTable({rows:3,cols:3,withHeaderRow:true}));
    button('+ Row','Add row',c=>c.addRowAfter());
    button('+ Col','Add column',c=>c.addColumnAfter());
    function refreshButtons() {
        if (!editor) return;
        for (const [b,args] of buttons) b.setAttribute('aria-pressed',String(editor.isActive(...args)));
        for (const b of tools.querySelectorAll('button[title^="Add "]')) b.hidden=!editor.isActive('table');
    }
    function list() {
        const nav=el('nav');
        const term=search.value.trim().toLowerCase();
        nav.replaceChildren();
        const keys = [seed,...Array.from(pages.keys()).filter(k=>k!==seed).sort().reverse()];
        for (const key of keys) {
            if (term && !pageName(key).toLowerCase().includes(term) &&
                !doc.getXmlFragment(key).toString().toLowerCase().includes(term)) continue;
            const b = document.createElement('button');
            b.textContent=pageName(key);
            if (key===current) b.setAttribute('aria-current','page');
            b.onclick=()=>open(key);
            nav.append(b);
        }
        if (!nav.childElementCount) nav.textContent='No matching pages';
    }
    function open(key) {
        editor?.destroy();
        editor=null;
        current=key;
        title.value=pageName(key);
        editor=new Editor({
            element:el('.editor'),
            extensions:[
                StarterKit.configure({undoRedo:false,link:{openOnClick:false,autolink:false}}),
                TableKit,TaskList,TaskItem,safeImage,
                Collaboration.configure({document:doc,field:key})
            ],
            editorProps:{attributes:{'aria-label':'Journal text',role:'textbox','aria-multiline':'true'}},
            onTransaction:refreshButtons
        });
        list();
        refreshButtons();
    }
    function create(name,html) {
        const key=Date.now()+'-'+uuid();
        search.value='';
        pages.set(key,name.slice(0,120));
        open(key);
        if (html) editor.commands.setContent(html);
        else { title.focus(); title.select(); }
    }
    title.onchange=()=>{ title.value=title.value.trim() || 'Untitled page'; pages.set(current,title.value); };
    pages.observe(()=>{
        if (document.activeElement!==title) title.value=pageName(current);
        list();
    });
    search.oninput=list;
    el('.new-page').onclick=()=>create('Untitled page');
    el('.import-word').onclick=()=>file.click();
    file.onchange=async()=>{
        const uploaded=file.files[0];
        if (!uploaded) return;
        file.value='';
        const importer=el('.import-word');
        importer.disabled=true;
        feedback.textContent='Reading Word document…';
        try {
            const result=await wordContent(uploaded);
            if (closed) return;
            if (Y.encodeStateAsUpdate(doc).length + result.html.length*2 > limit)
                throw Error('Not enough journal space. Try a smaller document or remove large images.');
            create(uploaded.name.replace(/\.docx$/i,''),result.html);
            feedback.textContent=result.warnings?'Imported as a new page. Some Word styles or images could not be converted. Review the page.':'Imported as a new shared page.';
        } catch(e) { feedback.textContent=e.message?.startsWith('Choose') || e.message?.startsWith('Not enough') ? e.message : 'Could not import this document. Use an unlocked .docx file with readable content.'; }
        finally {importer.disabled=false;}
    };
    el('.export-page').onclick=()=>{
        const a=document.createElement('a');
        const body=DOMPurify.sanitize(editor.getHTML());
        a.href=URL.createObjectURL(new Blob(['<!doctype html><meta charset="utf-8"><style>body{max-width:52rem;margin:auto;font:18px/1.6 Georgia}img{max-width:100%}table{border-collapse:collapse}td,th{padding:.4rem;border:1px solid}</style>',body],{type:'text/html'}));
        a.download=pageName(current)+'.html';
        a.click();
        setTimeout(()=>URL.revokeObjectURL(a.href),10000);
    };
    host.inert=true;
    const start = () => {
        if (closed) return;
        open(seed);
        host.inert=false;
        stop=synchronize(doc,id,cache,status,el('.readers'));
    };
    cache.whenSynced.then(start).catch(()=>{status.textContent='Unable to load the local journal. Check browser storage.';});

    return {async close(){
        closed=true;
        editor?.destroy();
        host.replaceChildren();
        host.inert=false;
        if (stop) await stop();
        await cache.destroy();
        doc.destroy();
    }};
}
