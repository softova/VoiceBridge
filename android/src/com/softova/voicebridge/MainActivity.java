package com.softova.voicebridge;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.media.*;
import android.os.*;
import android.security.keystore.*;
import android.speech.tts.TextToSpeech;
import android.util.Base64;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.net.*;
import java.security.KeyStore;
import java.util.*;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;
import org.json.*;

public class MainActivity extends Activity {
  // themes: bg,panel,me,peer,text,muted
  static final int[][] THEMES={
    {0xFF0B1D33,0xFF122A47,0xFF22B8F0,0xFFFF8A3D,0xFFF2F7FC,0xFF9FB6CC},
    {0xFF050807,0xFF0D1512,0xFF39FF88,0xFFB6FF39,0xFFEFFFF5,0xFF8FB8A2},
    {0xFF1B1035,0xFF2A1A52,0xFF9D6BFF,0xFFFF6BCB,0xFFF5EFFF,0xFFB9A6E8},
    {0xFF17181A,0xFF232428,0xFFD9A441,0xFFF0D9A0,0xFFF7F2E7,0xFFA8A29A},
    {0xFF04222B,0xFF07333F,0xFF18C8C8,0xFFFF7A66,0xFFEAFBFB,0xFF8FC3C9}};
  static final String[] THEME_NAMES={"深蓝青橙","午夜荧光","深紫粉","炭灰金","海洋青"};
  static final String[][] LANGS={{"中","zh-CN"},{"EN","en"},{"FR","fr"},{"IT","it"},{"ES","es"},{"DE","de"},{"日","ja"},{"韩","ko"}};
  int theme=0; boolean dialogue=true, running=false;
  LinearLayout root; TextView status, peerText, meText, peerTitle, meTitle;
  ScrollView peerScroll, meScroll; Spinner myLang, peerLang, themeSpin;
  Button modeBtn, startBtn; EditText typed;
  String peerLines="", meLines="", peerCur="", meCur="";
  Ws sessMe, sessPeer; AudioRecord rec; AudioTrack track; Thread recThread;
  volatile long lastPlayEnd=0; TextToSpeech tts;
  SharedPreferences pref;

  int c(int i){return THEMES[theme][i];}
  GradientDrawable bg(int color,int r){GradientDrawable d=new GradientDrawable();d.setColor(color);d.setCornerRadius(r);return d;}
  TextView tv(String s,int size,int color,boolean bold){TextView t=new TextView(this);t.setText(s);t.setTextSize(size);t.setTextColor(color);if(bold)t.setTypeface(Typeface.DEFAULT_BOLD);return t;}
  Button btn(String s){Button b=new Button(this);b.setText(s);b.setTextColor(c(4));b.setBackground(bg(c(1),24));b.setAllCaps(false);return b;}
  LinearLayout.LayoutParams lp(int w,int h,float wt){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(w,h,wt);p.setMargins(6,6,6,6);return p;}

  protected void onCreate(Bundle b){super.onCreate(b);
    pref=getSharedPreferences("vb",MODE_PRIVATE); theme=pref.getInt("theme",0);
    tts=new TextToSpeech(this,new TextToSpeech.OnInitListener(){public void onInit(int s){}});
    buildUi();
    if(loadKey().length()==0) status.setText("未填 Google Key：点「设置」填入后开始同传");
  }
  void buildUi(){
    root=new LinearLayout(this); root.setOrientation(LinearLayout.VERTICAL);
    root.setBackgroundColor(c(0)); root.setPadding(18,84,18,110);
    LinearLayout head=new LinearLayout(this); head.setGravity(Gravity.CENTER_VERTICAL);
    head.addView(tv("声桥同传 VoiceBridge",19,c(4),true),lp(0,-2,1));
    Button themeBtn=btn("主题");
    themeBtn.setOnClickListener(new View.OnClickListener(){public void onClick(View v){
      theme=(theme+1)%THEMES.length; pref.edit().putInt("theme",theme).apply(); buildUi(); status.setText("主题："+THEME_NAMES[theme]);}});
    root.addView(head);
    LinearLayout row=new LinearLayout(this);
    modeBtn=btn(dialogue?"双向对话":"单向听译");
    modeBtn.setOnClickListener(new View.OnClickListener(){public void onClick(View v){dialogue=!dialogue;modeBtn.setText(dialogue?"双向对话":"单向听译");status.setText(dialogue?"双向：上下双框各看各的":"听译：只译对方语言");}});
    row.addView(modeBtn,lp(0,-2,1));
    myLang=langSpin(0); peerLang=langSpin(1);
    row.addView(tv("我",14,c(2),true)); row.addView(myLang,lp(0,-2,1));
    row.addView(tv("对方",14,c(3),true)); row.addView(peerLang,lp(0,-2,1));
    root.addView(row);
    status=tv("就绪",13,c(5),false); root.addView(status);
    // peer box (top)
    peerTitle=tv("对方",16,c(3),true); root.addView(peerTitle);
    peerText=tv("",20,c(4),true); peerText.setLineSpacing(6,1.15f);
    peerScroll=new ScrollView(this); peerScroll.setBackground(bg(c(1),28)); peerScroll.setPadding(22,18,22,18); peerScroll.addView(peerText);
    root.addView(peerScroll,lp(-1,0,1));
    meTitle=tv("我",16,c(2),true); root.addView(meTitle);
    meText=tv("",20,c(4),true); meText.setLineSpacing(6,1.15f);
    meScroll=new ScrollView(this); meScroll.setBackground(bg(c(1),28)); meScroll.setPadding(22,18,22,18); meScroll.addView(meText);
    root.addView(meScroll,lp(-1,0,1));
    LinearLayout trow=new LinearLayout(this);
    typed=new EditText(this); typed.setHint("打字播报，输入中文…"); typed.setTextColor(c(4)); typed.setHintTextColor(c(5)); typed.setBackground(bg(c(1),24)); typed.setPadding(24,10,24,10);
    trow.addView(typed,lp(0,-2,1));
    Button speak=btn("播报"); speak.setOnClickListener(new View.OnClickListener(){public void onClick(View v){typedSpeak();}});
    trow.addView(speak,lp(-2,-2,0)); root.addView(trow);
    LinearLayout brow=new LinearLayout(this);
    startBtn=btn(running?"停止":"开始同传"); startBtn.setTextSize(18); startBtn.setBackground(bg(c(2),28)); startBtn.setTextColor(0xFF06121F);
    startBtn.setOnClickListener(new View.OnClickListener(){public void onClick(View v){if(running)stopAll();else startAll();}});
    brow.addView(startBtn,lp(0,-2,2));
    Button phrase=btn("话术"); phrase.setOnClickListener(new View.OnClickListener(){public void onClick(View v){showList(true);}});
    Button gloss=btn("术语"); gloss.setOnClickListener(new View.OnClickListener(){public void onClick(View v){showList(false);}});
    Button set=btn("设置"); set.setOnClickListener(new View.OnClickListener(){public void onClick(View v){showSettings();}});
    brow.addView(themeBtn,lp(0,-2,1)); brow.addView(phrase,lp(0,-2,1)); brow.addView(gloss,lp(0,-2,1)); brow.addView(set,lp(0,-2,1));
    root.addView(brow);
    setContentView(root);
    renderSubs();
  }
  Spinner langSpin(int sel){String[] n=new String[LANGS.length];for(int i=0;i<n.length;i++)n[i]=LANGS[i][0];
    Spinner s=new Spinner(this);s.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_spinner_dropdown_item,n));s.setSelection(sel);return s;}
  String myCode(){return LANGS[myLang.getSelectedItemPosition()][1];}
  String peerCode(){return LANGS[peerLang.getSelectedItemPosition()][1];}
  void renderSubs(){
    peerText.setText(peerLines+(peerCur.length()>0?"\n"+peerCur:""));
    meText.setText(meLines+(meCur.length()>0?"\n"+meCur:""));
    peerScroll.post(new Runnable(){public void run(){peerScroll.fullScroll(View.FOCUS_DOWN);}});
    meScroll.post(new Runnable(){public void run(){meScroll.fullScroll(View.FOCUS_DOWN);}});
  }
  void addSub(final boolean me,final String orig,final String trans){
    runOnUiThread(new Runnable(){public void run(){
      String line=(orig.length()>0?orig+"\n":"")+(trans.length()>0?trans:"");
      if(me){meCur=line;}else{peerCur=line;}
      renderSubs();
    }});
  }
  void commitSub(final boolean me){
    runOnUiThread(new Runnable(){public void run(){
      if(me&&meCur.length()>0){meLines+=(meLines.length()>0?"\n\n":"")+meCur;meCur="";}
      if(!me&&peerCur.length()>0){peerLines+=(peerLines.length()>0?"\n\n":"")+peerCur;peerCur="";}
      renderSubs();
    }});
  }
  void setStatus(final String s){runOnUiThread(new Runnable(){public void run(){status.setText(s);}});}

  // ---- Key storage: AndroidKeyStore AES-GCM ----
  SecretKey keyStoreKey()throws Exception{
    KeyStore ks=KeyStore.getInstance("AndroidKeyStore"); ks.load(null);
    if(ks.containsAlias("vbkey"))return ((KeyStore.SecretKeyEntry)ks.getEntry("vbkey",null)).getSecretKey();
    KeyGenerator g=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
    g.init(new KeyGenParameterSpec.Builder("vbkey",KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
      .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());
    return g.generateKey();
  }
  void saveKey(String k){try{
    Cipher ci=Cipher.getInstance("AES/GCM/NoPadding"); ci.init(Cipher.ENCRYPT_MODE,keyStoreKey());
    pref.edit().putString("kiv",Base64.encodeToString(ci.getIV(),Base64.NO_WRAP))
      .putString("kct",Base64.encodeToString(ci.doFinal(k.getBytes("UTF-8")),Base64.NO_WRAP)).apply();
  }catch(Exception e){toast("Key 保存失败");}}
  String loadKey(){try{
    String iv=pref.getString("kiv",""),ct=pref.getString("kct","");
    if(iv.length()==0)return "";
    Cipher ci=Cipher.getInstance("AES/GCM/NoPadding");
    ci.init(Cipher.DECRYPT_MODE,keyStoreKey(),new GCMParameterSpec(128,Base64.decode(iv,Base64.NO_WRAP)));
    return new String(ci.doFinal(Base64.decode(ct,Base64.NO_WRAP)),"UTF-8");
  }catch(Exception e){return "";}}
  void toast(String s){Toast.makeText(this,s,Toast.LENGTH_SHORT).show();}

  void showSettings(){
    final EditText e=new EditText(this); e.setHint("Google API Key"); e.setInputType(0x81);
    if(loadKey().length()>0)e.setHint("已保存 Key，留空保持，填新覆盖");
    new AlertDialog.Builder(this).setTitle("设置 · Google Key").setView(e)
      .setMessage("Key 加密保存在本机，不上传不进日志。引擎 Gemini Live 同传。")
      .setPositiveButton("保存",new DialogInterface.OnClickListener(){public void onClick(DialogInterface d,int w){
        String k=e.getText().toString().trim(); if(k.length()>0){saveKey(k);status.setText("Key 已保存，可以开始同传");} }})
      .setNegativeButton("取消",null).show();
  }
  // phrasebook / glossary: default empty, user adds
  void showList(final boolean phrase){
    final String prefKey=phrase?"phrases":"glossary";
    JSONArray arr; try{arr=new JSONArray(pref.getString(prefKey,"[]"));}catch(Exception e){arr=new JSONArray();}
    final JSONArray items=arr; String[] labels=new String[items.length()];
    for(int i=0;i<labels.length;i++)labels[i]=items.optString(i);
    final EditText e=new EditText(this); e.setHint(phrase?"新增话术，如：请稍等":"新增术语，如：逆变器=inverter");
    LinearLayout box=new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL); box.addView(e);
    ListView lv=new ListView(this); lv.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_list_item_1,labels));
    lv.setOnItemClickListener(new AdapterView.OnItemClickListener(){public void onItemClick(AdapterView<?> p,View v,int i,long id){
      String s=items.optString(i); if(phrase){typed.setText(s);typedSpeak();} }});
    box.addView(lv);
    new AlertDialog.Builder(this).setTitle(phrase?"话术板（点一条播报）":"术语表（默认空，自己加）").setView(box)
      .setPositiveButton("添加",new DialogInterface.OnClickListener(){public void onClick(DialogInterface d,int w){
        String s=e.getText().toString().trim(); if(s.length()>0){items.put(s);pref.edit().putString(prefKey,items.toString()).apply();toast("已添加");}}})
      .setNegativeButton("关闭",null).show();
  }
  String glossaryInstr(){
    try{JSONArray a=new JSONArray(pref.getString("glossary","[]")); if(a.length()==0)return "";
      StringBuilder sb=new StringBuilder("Use these fixed translations: ");
      for(int i=0;i<a.length();i++)sb.append(a.optString(i)).append("; ");
      return sb.toString();}catch(Exception e){return "";}
  }
  void typedSpeak(){
    final String text=typed.getText().toString().trim(); if(text.length()==0){toast("先输入要播报的话");return;}
    final String key=loadKey();
    if(key.length()==0){toast("未填 Key，先点设置填入");return;}
    status.setText("翻译播报中…");
    new Thread(new Runnable(){public void run(){
      try{
        String prompt="Translate to "+peerCode()+" only, no explanation: "+text;
        JSONObject body=new JSONObject(); JSONArray contents=new JSONArray(); JSONObject part=new JSONObject();
        part.put("text",prompt); JSONObject content=new JSONObject(); content.put("parts",new JSONArray().put(part)); contents.put(content); body.put("contents",contents);
        URL u=new URL("https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent");
        HttpURLConnection conn=(HttpURLConnection)u.openConnection(); conn.setRequestMethod("POST");
        conn.setRequestProperty("Content-Type","application/json"); conn.setRequestProperty("x-goog-api-key",key);
        conn.setDoOutput(true); conn.getOutputStream().write(body.toString().getBytes("UTF-8"));
        BufferedReader r=new BufferedReader(new InputStreamReader(conn.getInputStream(),"UTF-8"));
        StringBuilder sb=new StringBuilder(); String line; while((line=r.readLine())!=null)sb.append(line);
        JSONObject resp=new JSONObject(sb.toString());
        final String out=resp.getJSONArray("candidates").getJSONObject(0).getJSONObject("content").getJSONArray("parts").getJSONObject(0).getString("text").trim();
        runOnUiThread(new Runnable(){public void run(){
          meLines+=(meLines.length()>0?"\n\n":"")+text+"\n"+out; renderSubs(); status.setText("已播报");
          tts.setLanguage(Locale.forLanguageTag(peerCode())); tts.speak(out,TextToSpeech.QUEUE_FLUSH,null,"vb");
        }});
      }catch(final Exception e){setStatus("播报失败，检查 Key 和网络");}
    }}).start();
  }

  // ---- Gemini Live sessions ----
  String setupJson(String target){
    String instr=glossaryInstr();
    String ins=instr.length()==0?"":",\"systemInstruction\":{\"parts\":[{\"text\":\""+instr.replace("\"","'")+"\"}]}";
    return "{\"setup\":{\"model\":\"models/gemini-4-live-translate\",\"generationConfig\":{\"responseModalities\":[\"AUDIO\"],\"translationConfig\":{\"targetLanguageCode\":\""+target+"\",\"echoTargetLanguage\":false}},\"inputAudioTranscription\":{},\"outputAudioTranscription\":{},\"contextWindowCompression\":{\"triggerTokens\":50000,\"slidingWindow\":{\"targetTokens\":4000}},\"sessionResumption\":{}"+ins+"}}";
  }
  Ws makeSession(final boolean me,String target,final String key){
    final String[] orig={""}, trans={""};
    Ws ws=new Ws(new Ws.Listener(){
      public void onOpen(){}
      public void onError(String s){setStatus((me?"我的":"对方")+"会话: "+s);}
      public void onText(String s){
        try{
          JSONObject root=new JSONObject(s);
          if(root.has("setupComplete")){setStatus("同传中，说话即可");return;}
          if(root.has("error")){setStatus("引擎错误，检查 Key/额度");return;}
          JSONObject sc=root.optJSONObject("serverContent"); if(sc==null)return;
          JSONObject it=sc.optJSONObject("inputTranscription");
          if(it!=null&&it.optString("text").length()>0){orig[0]+=it.optString("text");addSub(me,orig[0],trans[0]);}
          JSONObject ot=sc.optJSONObject("outputTranscription");
          if(ot!=null&&ot.optString("text").length()>0){trans[0]+=ot.optString("text");addSub(me,orig[0],trans[0]);}
          JSONObject mt=sc.optJSONObject("modelTurn");
          if(mt!=null){JSONArray parts=mt.optJSONArray("parts");
            if(parts!=null)for(int i=0;i<parts.length();i++){
              JSONObject inline=parts.getJSONObject(i).optJSONObject("inlineData");
              if(inline!=null&&inline.optString("data").length()>0)playPcm(Base64.decode(inline.optString("data"),Base64.NO_WRAP));
            }}
          if(sc.optBoolean("turnComplete")){commitSub(me);orig[0]="";trans[0]="";}
        }catch(Exception e){}
      }});
    ws.connect("generativelanguage.googleapis.com",
      "/ws/google.ai.generativelanguage.v1beta.GenerativeService.BidiGenerateContent",key);
    // send setup after open (poll)
    final Ws fws=ws; final String setup=setupJson(target);
    new Thread(new Runnable(){public void run(){
      for(int i=0;i<100&&!fws.isOpen();i++){try{Thread.sleep(100);}catch(Exception e){}}
      if(fws.isOpen())fws.sendText(setup);
    }}).start();
    return ws;
  }
  void playPcm(byte[] pcm){
    if(track==null)return;
    // silence gate
    int peak=0; for(int i=0;i+1<pcm.length;i+=2){int v=Math.abs((short)(pcm[i]|(pcm[i+1]<<8)));if(v>peak)peak=v;}
    if(peak<260)return;
    track.write(pcm,0,pcm.length);
    lastPlayEnd=System.currentTimeMillis()+pcm.length/48;
  }
  void startAll(){
    String key=loadKey();
    if(key.length()==0){status.setText("未填 Google Key：点「设置」填入");showSettings();return;}
    if(checkSelfPermission(android.Manifest.permission.RECORD_AUDIO)!=PackageManager.PERMISSION_GRANTED){
      requestPermissions(new String[]{android.Manifest.permission.RECORD_AUDIO},1);return;}
    running=true; startBtn.setText("停止"); status.setText("连接引擎中…");
    int minBuf=AudioTrack.getMinBufferSize(24000,AudioFormat.CHANNEL_OUT_MONO,AudioFormat.ENCODING_PCM_16BIT);
    track=new AudioTrack(AudioManager.STREAM_MUSIC,24000,AudioFormat.CHANNEL_OUT_MONO,
      AudioFormat.ENCODING_PCM_16BIT,Math.max(minBuf,48000),AudioTrack.MODE_STREAM);
    track.play();
    sessPeer=makeSession(false,myCode(),key);
    if(dialogue)sessMe=makeSession(true,peerCode(),key);
    int rbuf=AudioRecord.getMinBufferSize(16000,AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT);
    rec=new AudioRecord(MediaRecorder.AudioSource.VOICE_COMMUNICATION,16000,
      AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT,Math.max(rbuf,6400));
    rec.startRecording();
    recThread=new Thread(new Runnable(){public void run(){
      byte[] buf=new byte[640]; // 20ms
      while(running){
        int n=rec.read(buf,0,buf.length); if(n<=0)continue;
        byte[] chunk=Arrays.copyOf(buf,n);
        // echo gate: while translated voice playing, send silence
        if(System.currentTimeMillis()<lastPlayEnd+250)Arrays.fill(chunk,(byte)0);
        String msg="{\"realtimeInput\":{\"audio\":{\"data\":\""+Base64.encodeToString(chunk,Base64.NO_WRAP)+"\",\"mimeType\":\"audio/pcm;rate=16000\"}}}";
        if(sessPeer!=null&&sessPeer.isOpen())sessPeer.sendText(msg);
        if(sessMe!=null&&sessMe.isOpen())sessMe.sendText(msg);
      }
    }}); recThread.start();
  }
  void stopAll(){
    running=false; startBtn.setText("开始同传"); status.setText("已停止");
    try{if(rec!=null){rec.stop();rec.release();rec=null;}}catch(Exception e){}
    try{if(track!=null){track.stop();track.release();track=null;}}catch(Exception e){}
    if(sessMe!=null){sessMe.close();sessMe=null;}
    if(sessPeer!=null){sessPeer.close();sessPeer=null;}
    commitSub(true); commitSub(false);
  }
  protected void onDestroy(){stopAll(); if(tts!=null)tts.shutdown(); super.onDestroy();}
}
