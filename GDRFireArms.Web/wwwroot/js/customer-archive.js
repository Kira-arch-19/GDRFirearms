(() => {
    const rows=document.getElementById('archiveRows'); if(!rows)return;
    const add=document.getElementById('addArchiveRow');
    const update=()=>{
        const list=Array.from(rows.querySelectorAll('.archive-row'));
        list.forEach((row,i)=>{
            row.querySelector('.row-title').textContent='Attività '+(i+1);
            row.querySelectorAll('[name]').forEach(x=>x.name=x.name.replace(/Rows\[\d+\]/,'Rows['+i+']'));
            const product=row.querySelector('.product');
            const option=product.selectedOptions[0];
            const selected=Boolean(product.value);
            const allowed=new Set((option?.dataset.fields||'').split(',').filter(Boolean));
            row.querySelectorAll('[data-product-field]').forEach(group=>{
                const field=group.dataset.productField;
                const show=selected && allowed.has(field);
                group.classList.toggle('d-none',!show);
                group.querySelectorAll('input,select').forEach(input=>{
                    input.disabled=!show;
                    if(!show) input.value='';
                });
                if(field==='Model') group.querySelector('label').textContent=option?.dataset.modelLabel||'Modello';
            });
            row.querySelectorAll('[data-product-common]').forEach(group=>{
                group.classList.toggle('d-none',!selected);
                group.querySelectorAll('input').forEach(input=>input.disabled=!selected);
            });
            const unit=option?.dataset.unit||'pz';
            row.querySelector('.unit').value=unit;
            const quantity=row.querySelector('[data-product-common="Quantity"] input');
            quantity.inputMode=unit==='kg'?'decimal':'numeric';
            quantity.placeholder=unit==='kg'?'Es. 1,250':'Es. 1';
            row.querySelector('.remove-row').disabled=list.length<=1;
            const n=row.querySelectorAll('.doc-option:checked').length;
            row.querySelector('.document-summary').textContent=n?n+' documenti selezionati':'Seleziona documenti';
        });
        add.disabled=list.length>=20;
    };
    add.addEventListener('click',()=>{if(!add.disabled){rows.append(document.getElementById('archiveTemplate').content.cloneNode(true));update();}});
    rows.addEventListener('click',e=>{const b=e.target.closest('.remove-row');if(b&&!b.disabled){b.closest('.archive-row').remove();update();}});
    rows.addEventListener('change',update);
    const dialog=document.getElementById('archiveDocumentDialog');
    const form=document.getElementById('archiveDocumentForm');
    const error=document.getElementById('archiveDocumentError');
    let target=null, saving=false;
    rows.addEventListener('click',e=>{const b=e.target.closest('.new-document');if(b){target=b.closest('.archive-row');form.reset();error.classList.add('d-none');dialog.showModal();}});
    document.getElementById('closeArchiveDocument').addEventListener('click',()=>{if(!saving)dialog.close();});
    dialog.addEventListener('cancel',e=>{if(saving)e.preventDefault();});
    function addOption(row,data,selected){
        const box=row.querySelector('details > div');
        let input=Array.from(box.querySelectorAll('.doc-option')).find(x=>x.value.toLowerCase()===data.id.toLowerCase());
        if(!input){const label=document.createElement('label');label.className='d-flex gap-2 p-2';input=document.createElement('input');input.type='checkbox';input.className='form-check-input doc-option';input.name='Rows[0].DocumentIds';input.value=data.id;const span=document.createElement('span');span.textContent=data.label;label.append(input,span);box.append(label);}
        if(selected)input.checked=true;
    }
    form.addEventListener('submit',async e=>{
        e.preventDefault();if(saving)return;saving=true;const button=form.querySelector('button[type=submit]');button.disabled=true;error.classList.add('d-none');
        try{const response=await fetch(form.action,{method:'POST',credentials:'same-origin',body:new FormData(form)});const result=await response.json().catch(()=>({}));if(!response.ok||!result.id)throw new Error((result.errors||[]).join(' ')||result.message||'Salvataggio non riuscito.');
            rows.querySelectorAll('.archive-row').forEach(row=>addOption(row,result,row===target));
            addOption(document.getElementById('archiveTemplate').content.querySelector('.archive-row'),result,false);
            dialog.close();update();
        }catch(ex){error.textContent=ex.message;error.classList.remove('d-none');}finally{saving=false;button.disabled=false;}
    });
    update();
})();
