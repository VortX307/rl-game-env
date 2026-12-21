
import asyncio
import json
import websockets


SERVER_URI = "ws://127.0.0.1:2027"


class NetworkInput:

    def __init__(self, uri=SERVER_URI):
        self.uri = uri
        self.websocket = None

    async def connect(self):
        self.websocket = await websockets.connect(self.uri)
        print("Connected to Unity!")

    async def send_action(self, steering=0.0, throttle=0.0, brake=0.0):
        if self.websocket is None:
            raise RuntimeError("Not connected to Unity")

        action = {
            "type": "action",
            "steering": max(-1.0, min(1.0, steering)),
            "throttle": max(-1.0, min(1.0, throttle)),
            "brake": max(0.0, min(1.0, brake))
        }

        await self.websocket.send(json.dumps(action))

    async def close(self):
        if self.websocket is not None:
            await self.websocket.close()
            self.websocket = None


async def main():

    controller = NetworkInput()

    try:
        await controller.connect()

        await controller.send_action(steering=0.0, throttle=1.0, brake=0.0)

        await asyncio.sleep(3)

        await controller.send_action(steering=1.0, throttle=0.5, brake=0.0)

        await asyncio.sleep(2)

        await controller.send_action(steering=0.0, throttle=0.0, brake=1.0)

        await asyncio.sleep(1)

        await controller.send_action()

    except Exception as e:
        print("Error:", e)

    finally:
        await controller.close()


if __name__ == "__main__":
    asyncio.run(main())
