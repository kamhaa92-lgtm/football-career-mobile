import urllib.request, xml.etree.ElementTree as ET, os, sys
BASE="https://dl.google.com/dl/android/maven2/"
OUT=os.path.expanduser("~/workspace/football-career/manual-apk/deps")
os.makedirs(OUT,exist_ok=True)
seen=set()
def fetch(g,a,v):
    key=(g,a)
    if key in seen: return
    seen.add(key)
    path=g.replace('.','/')+"/"+a+"/"+v+"/"+a+"-"+v
    try:
        pom=urllib.request.urlopen(BASE+path+".pom",timeout=30).read()
    except Exception as e:
        print("POM FAIL",g,a,v,e); return
    ns={'m':'http://maven.apache.org/POM/4.0.0'}
    root=ET.fromstring(pom)
    packaging=root.findtext('m:packaging',default='jar',namespaces=ns)
    ext='aar' if packaging=='aar' else 'jar'
    dest=os.path.join(OUT,f"{a}-{v}.{ext}")
    if not os.path.exists(dest):
        try:
            data=urllib.request.urlopen(BASE+path+"."+ext,timeout=60).read()
            open(dest,'wb').write(data); print("OK",dest,len(data))
        except Exception as e: print("DL FAIL",g,a,v,e)
    for d in root.findall('.//m:dependencies/m:dependency',ns):
        scope=d.findtext('m:scope',default='compile',namespaces=ns)
        if scope in ('test','provided'): continue
        dg=d.findtext('m:groupId',namespaces=ns); da=d.findtext('m:artifactId',namespaces=ns); dv=d.findtext('m:version',namespaces=ns)
        if dg and da and dv and '[' not in dv and '$' not in dv:
            fetch(dg,da,dv)
for g,a,v in [("androidx.appcompat","appcompat","1.6.1"),("androidx.core","core","1.9.0"),("androidx.games","games-activity","4.4.2"),("androidx.constraintlayout","constraintlayout","2.1.4"),("androidx.games","games-frame-pacing","1.10.0"),("com.android.billingclient","billing","8.3.0")]:
    fetch(g,a,v)
print("done",len(seen))
