"""Local tunnel for the Isaac Sim WebRTC client through Brev's port relay.
Client connects to 127.0.0.1 (49100/tcp signaling, 47998/udp media); traffic goes to the Brev relay ports.
Usage: python3 brev_stream_tunnel.py [relay_host] [tcp_public_port] [udp_public_port]"""
import socket, sys, threading, time
HOST = sys.argv[1] if len(sys.argv) > 1 else "global.prd.ga.run.brev.nvidia.com"
TCP_PUB = int(sys.argv[2]) if len(sys.argv) > 2 else 46796
UDP_PUB = int(sys.argv[3]) if len(sys.argv) > 3 else 26970
RELAY_IP = socket.gethostbyname(HOST)

def pipe(a, b):
    try:
        while True:
            d = a.recv(65536)
            if not d:
                break
            b.sendall(d)
    except OSError:
        pass
    finally:
        for s in (a, b):
            try: s.close()
            except OSError: pass

def tcp_server():
    ls = socket.socket(); ls.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    ls.bind(("127.0.0.1", 49100)); ls.listen(16)
    while True:
        c, _ = ls.accept()
        r = socket.create_connection((HOST, TCP_PUB), timeout=10); r.settimeout(None)
        print(f"[tunnel] tcp client connected -> {HOST}:{TCP_PUB}", flush=True)
        threading.Thread(target=pipe, args=(c, r), daemon=True).start()
        threading.Thread(target=pipe, args=(r, c), daemon=True).start()

def udp_server():
    loc = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); loc.bind(("0.0.0.0", 47998))   # WebRTC sockets are bound to the LAN address, not loopback
    up = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); up.bind(("0.0.0.0", 0))
    client = {"addr": None, "n_up": 0, "n_down": 0}
    def down():
        while True:
            d, _ = up.recvfrom(65536)
            if client["addr"]:
                loc.sendto(d, client["addr"]); client["n_down"] += 1
    threading.Thread(target=down, daemon=True).start()
    last = 0
    while True:
        d, a = loc.recvfrom(65536)
        client["addr"] = a
        up.sendto(d, (RELAY_IP, UDP_PUB)); client["n_up"] += 1
        if time.time() - last > 10:
            print(f"[tunnel] udp packets up {client['n_up']} down {client['n_down']}", flush=True); last = time.time()

print(f"[tunnel] 127.0.0.1:49100/tcp -> {HOST}:{TCP_PUB}   127.0.0.1:47998/udp -> {RELAY_IP}:{UDP_PUB}", flush=True)
threading.Thread(target=tcp_server, daemon=True).start()
udp_server()
