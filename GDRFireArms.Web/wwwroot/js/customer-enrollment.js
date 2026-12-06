(() => {
    const rows = document.getElementById('documentRows');
    if (!rows) return;
    const add = document.getElementById('addDocument');
    const template = document.getElementById('documentTemplate');
    function update() {
        const entries = Array.from(rows.querySelectorAll('.document-row'));
        entries.forEach((row,i) => {
            row.querySelector('.row-title').textContent = 'Documento ' + (i+1);
            row.querySelectorAll('[name]').forEach(input => {
                input.name = input.name.replace(/Documents\[\d+\]/, 'Documents['+i+']');
            });
        });
        document.getElementById('documentCount').textContent = entries.length + ' documenti';
        add.disabled = entries.length >= 10;
    }
    add.addEventListener('click', () => { if (!add.disabled) { rows.append(template.content.cloneNode(true)); update(); } });
    rows.addEventListener('click', e => { const button=e.target.closest('.remove-row'); if(button){button.closest('.document-row').remove(); update();} });
    rows.addEventListener('change', e => { if(e.target.type==='file') { const files=Array.from(e.target.files); e.target.closest('.document-row').querySelector('.file-count').textContent=files.map(f=>f.name).join(', '); } });
    document.getElementById('enrollmentForm').addEventListener('submit',e=>{
        const inputs=Array.from(rows.querySelectorAll('input[type=file]'));
        const files=inputs.flatMap(i=>Array.from(i.files));
        if(inputs.some(i=>i.files.length>5)||files.length>25||files.some(f=>f.size>10*1024*1024||f.size===0)||files.reduce((n,f)=>n+f.size,0)>50*1024*1024){e.preventDefault(); alert('Controlla i limiti degli allegati.');}
    });
    update();
})();
