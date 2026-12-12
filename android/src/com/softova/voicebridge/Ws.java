package com.softova.voicebridge;
import java.io.*;
import java.net.*;
import java.security.SecureRandom;
import java.util.*;
import javax.net.ssl.*;
import android.util.Base64;
// Minimal WebSocket client (TLS) for Gemini Live. Own implementation.
public class Ws {
  public interface Listener{void onText(String s);void onError(String s);void onOpen();}
  private SSLSocket sock; private OutputStream out; private InputStream in;
  private volatile boolean open; private final Listener l; private final Object sendLock=new Object();
  public Ws(Listener l){this.l=l;}
  public boolean isOpen(){return open;}
  public void connect(final String host,final String path,final String apiKey){
    new Thread(new Runnable(){public void run(){
      try{
        SSLSocketFactory f=(SSLSocketFactory)SSLSocketFactory.getDefault();
        sock=(SSLSocket)f.createSocket(host,443); sock.setSoTimeout(0);
        out=sock.getOutputStream(); in=new BufferedInputStream(sock.getInputStream());
        byte[] kb=new byte[16]; new SecureRandom().nextBytes(kb);
        String req="GET "+path+" HTTP/1.1\r\nHost: "+host+"\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: "+Base64.encodeToString(kb,Base64.NO_WRAP)+"\r\nSec-WebSocket-Version: 13\r\nx-goog-api-key: "+apiKey+"\r\n\r\n";
        out.write(req.getBytes("UTF-8")); out.flush();
        StringBuilder h=new StringBuilder(); int c; String tail="";
        while((c=in.read())!=-1){h.append((char)c); tail+=(char)c; if(tail.length()>4)tail=tail.substring(tail.length()-4); if(tail.equals("\r\n\r\n"))break;}
        if(h.toString().indexOf("101")<0){l.onError("连接失败: "+h.toString().split("\r\n")[0]); return;}
        open=true; l.onOpen(); recvLoop();
      }catch(Exception e){ if(open||true) l.onError("连接异常: "+e.getMessage()); }
      open=false;
    }}).start();
  }
  private void recvLoop() throws Exception{
    ByteArrayOutputStream frag=new ByteArrayOutputStream();
    while(open){
      int b0=in.read(); if(b0<0)break; int b1=in.read(); if(b1<0)break;
      boolean fin=(b0&0x80)!=0; int op=b0&0x0f; boolean masked=(b1&0x80)!=0; long len=b1&0x7f;
      if(len==126){len=(in.read()<<8)|in.read();}
      else if(len==127){len=0; for(int i=0;i<8;i++)len=(len<<8)|in.read();}
      byte[] mask=new byte[4]; if(masked)readFully(mask);
      byte[] payload=new byte[(int)len]; readFully(payload);
      if(masked)for(int i=0;i<payload.length;i++)payload[i]^=mask[i%4];
      if(op==8)break;
      if(op==9){sendFrame(0xA,payload); continue;}
      if(op==1||op==2||op==0){frag.write(payload); if(fin){l.onText(new String(frag.toByteArray(),"UTF-8")); frag.reset();}}
    }
  }
  private void readFully(byte[] b)throws Exception{int o=0;while(o<b.length){int n=in.read(b,o,b.length-o);if(n<0)throw new EOFException();o+=n;}}
  public void sendText(String s){try{sendFrame(1,s.getBytes("UTF-8"));}catch(Exception e){l.onError("发送失败: "+e.getMessage());}}
  private void sendFrame(int op,byte[] p)throws Exception{
    synchronized(sendLock){
      if(!open||out==null)return;
      ByteArrayOutputStream o=new ByteArrayOutputStream();
      o.write(0x80|op);
      byte[] mask=new byte[4]; new SecureRandom().nextBytes(mask);
      if(p.length<126)o.write(0x80|p.length);
      else if(p.length<65536){o.write(0x80|126);o.write(p.length>>8);o.write(p.length);}
      else{o.write(0x80|127);for(int i=7;i>=0;i--)o.write((int)((long)p.length>>(8*i)));}
      o.write(mask);
      for(int i=0;i<p.length;i++)o.write(p[i]^mask[i%4]);
      out.write(o.toByteArray()); out.flush();
    }
  }
  public void close(){open=false; try{if(sock!=null)sock.close();}catch(Exception e){}}
}
