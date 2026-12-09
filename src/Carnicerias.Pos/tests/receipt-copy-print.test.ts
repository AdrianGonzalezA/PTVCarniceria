import {describe,it,expect,vi} from 'vitest';
import {sendReceiptCopy} from '../src/receipt-copy-print';
describe('receipt copy printing',()=>{
 it('opens the system print selection and reports submission',async()=>{const print=vi.fn((options,done)=>done(true,''));expect(await sendReceiptCopy({print})).toEqual({status:'submitted'});expect(print.mock.calls[0][0]).toEqual({silent:false,printBackground:true});});
 it('distinguishes a canceled print request from a successful job',async()=>{expect(await sendReceiptCopy({print:(_,done)=>done(false,'Print job canceled')})).toEqual({status:'canceled'});});
 it('keeps printer errors visible instead of claiming success',async()=>{await expect(sendReceiptCopy({print:(_,done)=>done(false,'Printer unavailable')})).rejects.toThrow('RECEIPT_COPY_PRINT_FAILED');});
});
