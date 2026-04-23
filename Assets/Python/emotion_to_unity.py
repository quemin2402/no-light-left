import os
import cv2
import json
import socket
import time
import numpy as np
from tensorflow.keras.models import load_model

script_dir = os.path.dirname(os.path.abspath(__file__))
model_path = os.path.join(script_dir, "emotion_model.h5")

model = load_model(model_path)

SHOW_DEBUG_WINDOW = True
SMOOTHING_ALPHA = 0.65
MIN_DOMINANT_CONFIDENCE = 0.38
MIN_DOMINANT_MARGIN = 0.06
DISABLE_HAPPY_EMOTION = False
RAW_WEIGHTS = np.array([1.10, 1.00, 1.00, 0.15, 1.35, 1.25, 1.10], dtype=np.float32)

# Emotion labels
emotions = ['angry', 'disgust', 'fear', 'happy', 'neutral', 'sad', 'surprise']

# ===============================
# Load OpenCV face detector
# ===============================
face_cascade = cv2.CascadeClassifier(
    cv2.data.haarcascades + "haarcascade_frontalface_default.xml"
)

# ===============================
# UDP setup for Unity
# ===============================
UDP_IP = "127.0.0.1"
UDP_PORT = 5053
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
smoothed_prediction = None

# ===============================
# Open webcam
# ===============================
cap = cv2.VideoCapture(0)

if not cap.isOpened():
    print("ERROR: Could not open webcam.")
    exit()

last_send_time = 0.0
send_interval = 0.08  # ~12 packets/sec

print("Emotion tracking started...")


def calibrate_prediction(prediction):
    calibrated = prediction.astype(np.float32) * RAW_WEIGHTS
    if DISABLE_HAPPY_EMOTION:
        happy_value = float(calibrated[3])
        calibrated[3] = 0.0
        calibrated[4] += happy_value * 0.55
        calibrated[5] += happy_value * 0.25
        calibrated[6] += happy_value * 0.10
        calibrated[0] += happy_value * 0.10

    total = float(np.sum(calibrated))
    if total > 0.0:
        calibrated /= total

    return calibrated

while True:
    ret, frame = cap.read()
    if not ret:
        print("ERROR: Failed to read frame from webcam.")
        break

    gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)

    faces = face_cascade.detectMultiScale(
        gray,
        scaleFactor=1.3,
        minNeighbors=5
    )

    dominant_emotion = "none"
    fear_score = 0.0

    angry = 0.0
    disgust = 0.0
    fear = 0.0
    happy = 0.0
    neutral = 0.0
    sad = 0.0
    surprise = 0.0

    if len(faces) > 0:
        # берем самое большое лицо
        largest_face = max(faces, key=lambda f: f[2] * f[3])
        x, y, w, h = largest_face

        face = gray[y:y+h, x:x+w]
        face = cv2.resize(face, (48, 48))
        face = face / 255.0
        face = np.reshape(face, (1, 48, 48, 1))

        raw_prediction = model.predict(face, verbose=0)[0]
        prediction = calibrate_prediction(raw_prediction)

        if smoothed_prediction is None:
            smoothed_prediction = prediction.copy()
        else:
            smoothed_prediction = (
                smoothed_prediction * SMOOTHING_ALPHA +
                prediction * (1.0 - SMOOTHING_ALPHA)
            )

        best_index = int(np.argmax(smoothed_prediction))
        sorted_indices = np.argsort(smoothed_prediction)[::-1]
        best_score = float(smoothed_prediction[sorted_indices[0]])
        second_score = float(smoothed_prediction[sorted_indices[1]])
        score_margin = best_score - second_score

        if best_score >= MIN_DOMINANT_CONFIDENCE and score_margin >= MIN_DOMINANT_MARGIN:
            dominant_emotion = emotions[best_index]
        else:
            dominant_emotion = emotions[int(np.argmax(prediction))]

        angry = float(smoothed_prediction[0])
        disgust = float(smoothed_prediction[1])
        fear = float(smoothed_prediction[2])
        happy = float(smoothed_prediction[3])
        neutral = float(smoothed_prediction[4])
        sad = float(smoothed_prediction[5])
        surprise = float(smoothed_prediction[6])

        fear_score = (
            fear * 1.0 +
            surprise * 0.75 +
            sad * 0.35 +
            angry * 0.25 -
            happy * 0.30 -
            neutral * 0.15
        )

        fear_score = max(-1.0, min(1.0, fear_score))

        if SHOW_DEBUG_WINDOW:
            cv2.rectangle(frame, (x, y), (x + w, y + h), (255, 0, 0), 2)

            cv2.putText(
                frame,
                f"{dominant_emotion} {best_score:.2f}",
                (x, y - 10),
                cv2.FONT_HERSHEY_SIMPLEX,
                0.9,
                (0, 255, 0),
                2
            )

            top_indices = np.argsort(smoothed_prediction)[::-1][:3]
            for i, idx in enumerate(top_indices):
                debug_text = f"{emotions[idx]}: {smoothed_prediction[idx]:.2f}"
                cv2.putText(
                    frame,
                    debug_text,
                    (x, y + h + 25 + (i * 22)),
                    cv2.FONT_HERSHEY_SIMPLEX,
                    0.55,
                    (255, 255, 0),
                    2
                )
    else:
        smoothed_prediction = None

    current_time = time.time()
    if current_time - last_send_time >= send_interval:
        packet = {
            "dominantEmotion": dominant_emotion,
            "fearScore": float(fear_score),
            "angry": angry,
            "disgust": disgust,
            "fear": fear,
            "happy": happy,
            "neutral": neutral,
            "sad": sad,
            "surprise": surprise,
            "timestamp": current_time
        }

        message = json.dumps(packet).encode("utf-8")
        sock.sendto(message, (UDP_IP, UDP_PORT))
        last_send_time = current_time

        # demo show
        if SHOW_DEBUG_WINDOW:
            cv2.imshow("Emotion Detector", frame)

            if cv2.waitKey(1) & 0xFF == ord("q"):
                break

cap.release()

if SHOW_DEBUG_WINDOW:
    cv2.destroyAllWindows()

sock.close()
