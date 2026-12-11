import { DOCUMENT } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { StoredReceiptDocument } from './receipt-pdf-client';
@Injectable({ providedIn: 'root' })
export class BrowserReceiptClient {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private current: HTMLDialogElement | null = null;
  preview(detail: StoredReceiptDocument, canOpen: () => boolean = () => true): Promise<void> {
    return this.open(detail, false, canOpen);
  }
  print(detail: StoredReceiptDocument): Promise<void> {
    return this.open(detail, true);
  }
  async save(detail: StoredReceiptDocument): Promise<string> {
    const response = await firstValueFrom(
      this.http.get(this.path(detail, 'pdf'), {
        withCredentials: true,
        observe: 'response',
        responseType: 'blob',
      }),
    );
    if (!response.body) throw new Error('No se pudo descargar la copia PDF.');
    const number=detail.fiscal?String(detail.fiscal.pointOfSale).padStart(5,'0')+'-'+String(detail.fiscal.number).padStart(8,'0'):'';
    const filename=(detail.internalNote?'nota-credito-no-fiscal-'+detail.internalNote.number:detail.creditNote?'nota-credito':'comprobante')+(number?'-'+number:'')+'-copia.pdf';
    const url = URL.createObjectURL(response.body);
    const anchor = this.document.createElement('a');
    anchor.href = url;
    anchor.download = filename;
    this.document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
    return filename;
  }
  private path(detail: StoredReceiptDocument, type: 'html' | 'pdf'): string {
    if (detail.copyScope === 'posReturn' && detail.internalNote) return '/api/pos/returns/' + encodeURIComponent(detail.internalNote.returnId) + '/internal-note-copy.' + type;
    if (detail.copyScope === 'fiscalInbox') return '/api/sales/' + encodeURIComponent(detail.sale.id) + '/fiscal-inbox-copy.' + type;
    return (
      '/api/admin/receipts/' +
      (detail.creditNote || detail.internalNote
        ? 'returns/' + encodeURIComponent((detail.creditNote ?? detail.internalNote)!.returnId)
        : 'sales/' + encodeURIComponent(detail.sale.id)) +
      '/copy.' +
      type
    );
  }
  private frameHtml(html: string): string {
    const nonce=this.document.querySelector<HTMLScriptElement>('script[nonce]')?.nonce;
    if(!nonce)return html;
    const parsed=new DOMParser().parseFromString(html,'text/html');
    parsed.querySelectorAll('style').forEach(style=>style.setAttribute('nonce',nonce));
    const rules:string[]=[];
    parsed.querySelectorAll<HTMLElement>('[style]').forEach((element,index)=>{
      const name='ri-receipt-inline-'+index;
      rules.push('.'+name+'{'+element.getAttribute('style')+'}');
      element.classList.add(name);element.removeAttribute('style');
    });
    if(rules.length){const style=parsed.createElement('style');style.setAttribute('nonce',nonce);style.textContent=rules.join('\n');parsed.head.append(style);}
    return '<!doctype html>'+parsed.documentElement.outerHTML;
  }
  private async open(detail: StoredReceiptDocument, print: boolean, canOpen: () => boolean = () => true): Promise<void> {
    const html = await firstValueFrom(
      this.http.get(this.path(detail, 'html'), { withCredentials: true, responseType: 'text' }),
    );
    if (!canOpen()) return;
    this.current?.close();
    const dialog = this.document.createElement('dialog');
    this.current = dialog;
    dialog.className = 'browser-receipt-dialog';
    dialog.setAttribute('aria-label', 'Vista del comprobante guardado');
    const toolbar = this.document.createElement('div');
    toolbar.className = 'browser-receipt-toolbar';
    const title = this.document.createElement('strong');
    title.textContent = 'Copia del comprobante';
    toolbar.appendChild(title);
    const frame = this.document.createElement('iframe');
    frame.title = 'Comprobante de compra';
    frame.setAttribute('sandbox', 'allow-same-origin allow-modals');
    const status = this.document.createElement('span');
    status.setAttribute('role', 'status');
    const printButton = this.document.createElement('button');
    printButton.type = 'button';
    printButton.textContent = 'Imprimir';
    printButton.disabled = true;
    const printFrame = () => {
      if (!canOpen()) { dialog.close(); return; }
      const content = frame.contentWindow;
      if (!content) throw new Error('No se pudo abrir la impresión del comprobante.');
      content.focus();
      content.print();
    };
    printButton.addEventListener('click', () => {
      try {
        printFrame();
      } catch {
        status.textContent = 'No se pudo abrir la impresión. Podés descargar el PDF.';
      }
    });
    const pdfButton = this.document.createElement('button');
    pdfButton.type = 'button';
    pdfButton.textContent = 'PDF';
    pdfButton.addEventListener('click', () => {
      if (!canOpen()) { dialog.close(); return; }
      pdfButton.disabled = true;
      void this.save(detail)
        .then(() => (status.textContent = 'Copia PDF descargada.'))
        .catch(() => (status.textContent = 'No se pudo descargar el PDF. Podés reintentar.'))
        .finally(() => (pdfButton.disabled = false));
    });
    const close = this.document.createElement('button');
    close.type = 'button';
    close.textContent = 'Cerrar';
    close.addEventListener('click', () => dialog.close());
    toolbar.append(printButton, pdfButton, close, status);
    dialog.append(toolbar, frame);
    this.document.body.appendChild(dialog);
    dialog.addEventListener(
      'close',
      () => {
        dialog.remove();
        if (this.current === dialog) this.current = null;
      },
      { once: true },
    );
    dialog.addEventListener('keydown', (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'p') {
        event.preventDefault();
        printFrame();
      }
    });
    await new Promise<void>((resolve, reject) => {
      const timeout = setTimeout(() => {
        dialog.close();
        reject(new Error('No se pudo cargar el visor del comprobante. Reintentá.'));
      }, 10000);
      frame.addEventListener(
        'load',
        () => {
          clearTimeout(timeout);
          printButton.disabled = false;
          resolve();
        },
        { once: true },
      );
      dialog.addEventListener(
        'close',
        () => {
          clearTimeout(timeout);
          resolve();
        },
        { once: true },
      );
      frame.srcdoc = this.frameHtml(html);
      dialog.showModal();
    });
    if (print && dialog.isConnected && canOpen()) printFrame();
  }
}
