"""Receive one HTTP PUT into a new file, then exit. Usage: receive_file.py <host> <port> <token> <path>"""
import http.server
import os
import sys

CHUNK_BYTES = 1 << 20


def receive(host, port, token, path):
    """Serve until PUT /<token> has stored a complete body at path, which must not exist yet."""
    partial = path + '.partial'

    class Handler(http.server.BaseHTTPRequestHandler):
        def do_PUT(self):
            if self.path != '/' + token:
                self.send_error(403)
                return
            remaining = int(self.headers['Content-Length'])
            with open(partial, 'wb') as output:
                while remaining and (chunk := self.rfile.read(min(remaining, CHUNK_BYTES))):
                    output.write(chunk)
                    remaining -= len(chunk)
            if remaining:
                self.send_error(400)
                return
            os.link(partial, path)
            os.unlink(partial)
            self.send_response(200)
            self.end_headers()
            self.server.complete = True

    server = http.server.HTTPServer((host, port), Handler)
    server.complete = False
    while not server.complete:
        server.handle_request()


if __name__ == '__main__':
    receive(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4])
