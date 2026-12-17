import { Component, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CloverClient, CloverContext, CloverIntent } from '../../core/sales/clover-client';
@Component({selector:'app-clover-payment',templateUrl:'./clover-payment.html'})
export class CloverPayment {
 readonly draftId = input.required<string>(); readonly checkoutId = input<string | null>(null);
 readonly paymentMode = input<'card'|'qr'>('card'); readonly instrumentId = input.required<string>(); readonly phase = input<string | undefined>();
 readonly prepare = input.required<() => Promise<CloverContext>>();
 readonly changed = output<void>(); readonly busyChange = output<boolean>();
 protected readonly intent = signal<CloverIntent | null>(null); protected readonly busy = signal(false);
 protected readonly error = signal<string | null>(null);
 private readonly client = inject(CloverClient); private timer: ReturnType<typeof setTimeout> | null = null;
 private dead = false; private polls = 0;
 constructor() {
  effect(() => { const c=this.context(); const phase=this.phase(); untracked(() => { if(c && phase!=='Prepared' && !this.busy()) void this.recover(c); }); });
  inject(DestroyRef).onDestroy(() => { this.dead=true; if(this.timer)clearTimeout(this.timer); });
 }
 private context(): CloverContext | null { const checkoutId=this.checkoutId(); return checkoutId ? {draftId:this.draftId(),checkoutId,instrumentId:this.instrumentId()} : null; }
 private async recover(c: CloverContext) {
  try { const result=await firstValueFrom(this.client.current(c)); if(!this.dead){this.intent.set(result);this.schedule();} }
  catch { if(!this.dead)this.error.set('No se pudo recuperar el cobro. Consultá antes de volver a cobrar.'); }
 }
 protected async command(action: 'start' | 'qr' | 'check' | 'cancel' | 'decision', accept?: boolean): Promise<void> {
  if(this.busy())return; if(this.timer)clearTimeout(this.timer); this.busy.set(true);this.busyChange.emit(true);this.error.set(null);
  try {
   const c=(action==='start'||action==='qr')?await this.prepare()():this.context(); if(!c)throw Error('No hay cobro confirmado');
   const challenge=this.intent()?.challenge;
   const result=await firstValueFrom(this.client.execute(c,action,action==='decision'&&challenge?{challengeId:challenge.id,accept:accept===true}:undefined));
   if(this.dead)return;this.intent.set(result);this.changed.emit();
  } catch { if(!this.dead)this.error.set('No se pudo confirmar la respuesta. El cobro queda guardado: consultá su estado; no vuelvas a cobrarlo por otro medio.'); }
  finally { if(!this.dead){this.busy.set(false);this.busyChange.emit(false);this.schedule();} }
 }
 private schedule() {
  if(this.dead || !this.intent() || ['Approved','Rejected'].includes(this.intent()!.status) || this.intent()?.challenge || this.polls>=24)return;
  if(this.timer)clearTimeout(this.timer);this.timer=setTimeout(() => { this.polls++;void this.command('check'); },this.polls<3?3000:5000);
 }
}
